//+------------------------------------------------------------------+
//| BoykaV3Strategy.mqh                                              |
//| Phase 3.1 local analysis port of the owner-approved BOYKA v3.   |
//| It deliberately has no networking or trading dependency.        |
//+------------------------------------------------------------------+
#ifndef BOYKA_V3_STRATEGY_MQH
#define BOYKA_V3_STRATEGY_MQH

struct BoykaV3Settings
{
   int    ZigZagLength;
   double FibFactor;
   int    AtrLength;
   double StopBufferAtr;
   double RewardRisk;
   int    ConfirmationWindowBars;
   bool   EnableReversal;
   bool   EnableContinuation;
   bool   AllowTouchOnly;
   bool   UseMinimumBodyAtr;
   double MinimumBodyAtr;
};

struct BoykaV3Signal
{
   bool     IsValid;
   bool     IsBuy;
   string   SetupType;
   string   ZoneType;
   datetime BarTime;
   double   Entry;
   double   StopLoss;
   double   TakeProfit1;
   double   TakeProfit2;
   double   TakeProfit3;
   double   Strength;
   string   Reason;
};

struct BoykaV3Zone
{
   bool     IsBuy;
   string   SetupType;
   string   ZoneType;
   datetime CreatedAt;
   int      CreatedIndex;
   double   Top;
   double   Bottom;
   int      TouchIndex;
   bool     Signalled;
};

// Pine ta.atr(length) uses a Wilder/RMA true-range average.  This implementation
// calculates the same recurrence from chronological MqlRates data.
double BoykaV3Atr(const MqlRates &rates[],const int index,const int length)
{
   if(index < length || length < 1)
      return 0.0;

   double atr=0.0;
   for(int i=1;i<=length;i++)
   {
      double tr=MathMax(rates[i].high-rates[i].low,
                        MathMax(MathAbs(rates[i].high-rates[i-1].close),
                                MathAbs(rates[i].low-rates[i-1].close)));
      atr+=tr;
   }
   atr/=length;
   for(int i=length+1;i<=index;i++)
   {
      double tr=MathMax(rates[i].high-rates[i].low,
                        MathMax(MathAbs(rates[i].high-rates[i-1].close),
                                MathAbs(rates[i].low-rates[i-1].close)));
      atr=((atr*(length-1))+tr)/length;
   }
   return atr;
}

bool BoykaV3FindLastPivots(const MqlRates &rates[],const int last,const int length,
                           int &high0,int &high1,int &low0,int &low1)
{
   high0=-1; high1=-1; low0=-1; low1=-1;
   // Confirmed pivots are used so no current-bar look-ahead leaks into signals.
   for(int i=last-length;i>=length;i--)
   {
      bool isHigh=true,isLow=true;
      for(int j=1;j<=length;j++)
      {
         if(rates[i].high<rates[i-j].high || rates[i].high<rates[i+j].high) isHigh=false;
         if(rates[i].low>rates[i-j].low || rates[i].low>rates[i+j].low)    isLow=false;
      }
      if(isHigh)
      {
         if(high0<0) high0=i;
         else if(high1<0) high1=i;
      }
      if(isLow)
      {
         if(low0<0) low0=i;
         else if(low1<0) low1=i;
      }
      if(high1>=0 && low1>=0) return true;
   }
   return false;
}

int BoykaV3MarketDirection(const MqlRates &rates[],const int last,const BoykaV3Settings &settings,
                           int &h0,int &h1,int &l0,int &l1)
{
   if(!BoykaV3FindLastPivots(rates,last,settings.ZigZagLength,h0,h1,l0,l1))
      return 0;

   // This is the BOYKA v3 EmreKb market-direction test, evaluated from
   // confirmed swing points.  The current state is bullish/bearish only after
   // the corresponding fib-factor displacement is present.
   if(rates[l0].low < rates[l1].low
      && rates[l0].low < rates[l1].low-MathAbs(rates[h0].high-rates[l1].low)*settings.FibFactor)
      return -1;
   if(rates[h0].high > rates[h1].high
      && rates[h0].high > rates[h1].high+MathAbs(rates[h1].high-rates[l0].low)*settings.FibFactor)
      return 1;

   // When the latest completed swing does not establish a new shift, retain
   // the most recent direction that did.
   for(int i=last-1;i>=settings.ZigZagLength*3;i--)
   {
      int sh0,sh1,sl0,sl1;
      if(!BoykaV3FindLastPivots(rates,i,settings.ZigZagLength,sh0,sh1,sl0,sl1))
         continue;
      if(rates[sl0].low < rates[sl1].low
         && rates[sl0].low < rates[sl1].low-MathAbs(rates[sh0].high-rates[sl1].low)*settings.FibFactor)
         return -1;
      if(rates[sh0].high > rates[sh1].high
         && rates[sh0].high > rates[sh1].high+MathAbs(rates[sh1].high-rates[sl0].low)*settings.FibFactor)
         return 1;
   }

   // The Pine variable retains its previous direction between fresh market
   // shifts.  This stateless EA scan uses the latest confirmed swing class as
   // its equivalent fallback, so active zones stay visible while price ranges.
   if(rates[h0].high>rates[h1].high && rates[l0].low>rates[l1].low)
      return 1;
   if(rates[h0].high<rates[h1].high && rates[l0].low<rates[l1].low)
      return -1;
   return 0;
}

int BoykaV3FindSourceCandle(const MqlRates &rates[],const int from,const int to,const bool wantBearish)
{
   int start=MathMin(from,to);
   int finish=MathMax(from,to);
   for(int i=finish;i>=start;i--)
   {
      bool bearish=rates[i].open>rates[i].close;
      if(bearish==wantBearish) return i;
   }
   return -1;
}

bool BoykaV3Touches(const MqlRates &bar,const BoykaV3Zone &zone)
{
   return bar.low<=zone.Top && bar.high>=zone.Bottom;
}

bool BoykaV3Confirmation(const MqlRates &rates[],const int index,const BoykaV3Zone &zone,
                         const double atr,const BoykaV3Settings &settings)
{
   if(index<1 || atr<=0.0) return false;
   const MqlRates current=rates[index];
   const MqlRates previous=rates[index-1];
   double body=MathAbs(current.close-current.open);
   bool bodyAllowed=!settings.UseMinimumBodyAtr || body>=atr*settings.MinimumBodyAtr;
   if(!bodyAllowed) return false;

   if(settings.AllowTouchOnly && index==zone.TouchIndex) return true;
   double middle=(zone.Top+zone.Bottom)/2.0;
   double lowerWick=MathMin(current.open,current.close)-current.low;
   double upperWick=current.high-MathMax(current.open,current.close);
   bool bullishRejection=current.close>current.open && current.low<=zone.Top
                        && current.close>middle && lowerWick>=body;
   bool bearishRejection=current.close<current.open && current.high>=zone.Bottom
                        && current.close<middle && upperWick>=body;
   bool bullishEngulfing=current.close>current.open && previous.close<previous.open
                         && current.open<=previous.close && current.close>=previous.open;
   bool bearishEngulfing=current.close<current.open && previous.close>previous.open
                         && current.open>=previous.close && current.close<=previous.open;
   bool bullishCloseBack=current.close>current.open && current.close>=zone.Bottom
                        && current.close<=zone.Top && current.low<=zone.Top;
   bool bearishCloseBack=current.close<current.open && current.close<=zone.Top
                        && current.close>=zone.Bottom && current.high>=zone.Bottom;
   return zone.IsBuy ? (bullishRejection || bullishEngulfing || bullishCloseBack)
                     : (bearishRejection || bearishEngulfing || bearishCloseBack);
}

double BoykaV3Strength(const MqlRates &bar,const BoykaV3Zone &zone,const int majorDirection,
                       const double entry,const double stop)
{
   double risk=MathAbs(entry-stop);
   if(risk<=0.0) return 0.0;
   double middle=(zone.Top+zone.Bottom)/2.0;
   double proximity=25.0*MathMax(0.0,1.0-MathAbs(entry-middle)/risk/2.0);
   bool aligned=(zone.IsBuy && majorDirection==1) || (!zone.IsBuy && majorDirection==-1);
   double structure=aligned ? 25.0 : 18.0;
   double zonePoints=zone.ZoneType=="OB" ? 15.0 : 12.0;
   bool directional=zone.IsBuy ? bar.close>bar.open : bar.close<bar.open;
   double candle=directional ? (MathAbs(bar.close-bar.open)>0.0 ? 15.0 : 10.0) : 8.0;
   double setup=zone.SetupType=="CONTINUATION" ? 20.0 : 15.0;
   return MathMin(100.0,structure+zonePoints+proximity+candle+setup);
}

void BoykaV3ClearSignal(BoykaV3Signal &signal)
{
   signal.IsValid=false;
   signal.IsBuy=false;
   signal.SetupType="";
   signal.ZoneType="";
   signal.BarTime=0;
   signal.Entry=0.0;
   signal.StopLoss=0.0;
   signal.TakeProfit1=0.0;
   signal.TakeProfit2=0.0;
   signal.TakeProfit3=0.0;
   signal.Strength=0.0;
   signal.Reason="";
}

void BoykaV3DeleteChartObjects(const string prefix)
{
   for(int index=ObjectsTotal(0,-1,-1)-1;index>=0;index--)
   {
      string name=ObjectName(0,index,-1,-1);
      if(StringFind(name,prefix)==0)
         ObjectDelete(0,name);
   }
}

void BoykaV3DrawZone(const BoykaV3Zone &zone,const ENUM_TIMEFRAMES timeframe,const int ordinal)
{
   string prefix="BoykaV3.Zone.";
   string name=prefix+IntegerToString(ordinal)+"."+IntegerToString((int)zone.CreatedAt);
   datetime rightEdge=TimeCurrent()+PeriodSeconds(timeframe)*10;
   color zoneColor=zone.IsBuy ? clrSeaGreen : clrTomato;
   if(!ObjectCreate(0,name,OBJ_RECTANGLE,0,zone.CreatedAt,zone.Top,rightEdge,zone.Bottom))
      return;
   ObjectSetInteger(0,name,OBJPROP_COLOR,zoneColor);
   ObjectSetInteger(0,name,OBJPROP_FILL,true);
   ObjectSetInteger(0,name,OBJPROP_BACK,true);
   ObjectSetInteger(0,name,OBJPROP_SELECTABLE,false);
   ObjectSetInteger(0,name,OBJPROP_HIDDEN,true);
   ObjectSetString(0,name,OBJPROP_TOOLTIP,(zone.IsBuy ? "DEMAND" : "SUPPLY")+" "+zone.SetupType+" "+zone.ZoneType);
}

void BoykaV3DrawLevel(const string suffix,const double price,const color lineColor,const string description)
{
   string name="BoykaV3.Level."+suffix;
   if(!ObjectCreate(0,name,OBJ_HLINE,0,0,price))
      return;
   ObjectSetInteger(0,name,OBJPROP_COLOR,lineColor);
   ObjectSetInteger(0,name,OBJPROP_WIDTH,1);
   ObjectSetInteger(0,name,OBJPROP_STYLE,STYLE_DASH);
   ObjectSetInteger(0,name,OBJPROP_SELECTABLE,false);
   ObjectSetInteger(0,name,OBJPROP_HIDDEN,true);
   ObjectSetString(0,name,OBJPROP_TEXT,description+" "+DoubleToString(price,_Digits));
}

void BoykaV3DrawSignalLevels(const BoykaV3Signal &signal)
{
   BoykaV3DeleteChartObjects("BoykaV3.Level.");
   BoykaV3DrawLevel("Entry",signal.Entry,clrDodgerBlue,"ENTRY");
   BoykaV3DrawLevel("Stop",signal.StopLoss,clrTomato,"SL");
   BoykaV3DrawLevel("TP1",signal.TakeProfit1,clrSeaGreen,"TP1");
   BoykaV3DrawLevel("TP2",signal.TakeProfit2,clrSeaGreen,"TP2");
   BoykaV3DrawLevel("TP3",signal.TakeProfit3,clrLimeGreen,"TP3");
}

// Builds a single analysis result for the newest fully closed bar. Chart
// objects are local visual aids only; Phase 3.3 remains responsible for any
// authenticated signal ingestion.
bool BoykaV3Analyse(const string symbol,const ENUM_TIMEFRAMES timeframe,
                    const BoykaV3Settings &settings,const bool drawObjects,
                    BoykaV3Signal &signal)
{
   BoykaV3ClearSignal(signal);
   if(settings.ZigZagLength<2 || settings.AtrLength<1 || settings.RewardRisk<=0.0 || settings.RewardRisk>5.0)
      return false;

   MqlRates rates[];
   ArraySetAsSeries(rates,false);
   int wanted=MathMax(300,settings.ZigZagLength*20+settings.AtrLength+20);
   int copied=CopyRates(symbol,timeframe,1,wanted,rates);
   if(copied<wanted/2) return false;
   int last=copied-1;
   int h0,h1,l0,l1;
   int market=BoykaV3MarketDirection(rates,last,settings,h0,h1,l0,l1);
   if(market==0)
   {
      if(drawObjects) BoykaV3DeleteChartObjects("BoykaV3.Zone.");
      return false;
   }

   // Reversal zone construction mirrors the Pine script: last opposite candle
   // in the swing range supplies OB; last opposite candle in the prior swing
   // range supplies BB/MB. The newest valid zone is analysed first.
   BoykaV3Zone zones[];
   ArrayResize(zones,0);
   bool isBuy=market==1;
   int obSource=isBuy ? BoykaV3FindSourceCandle(rates,h1,l0,true)
                      : BoykaV3FindSourceCandle(rates,l1,h0,false);
   int bbSource=isBuy ? BoykaV3FindSourceCandle(rates,l1,h1,false)
                      : BoykaV3FindSourceCandle(rates,h1,l1,true);
   int sources[2]={obSource,bbSource};
   for(int z=0;z<2;z++)
   {
      if(sources[z]<0) continue;
      int n=ArraySize(zones);
      ArrayResize(zones,n+1);
      zones[n].IsBuy=isBuy;
      zones[n].SetupType="REVERSAL";
      zones[n].ZoneType=z==0 ? "OB" : "BB";
      // A zone becomes actionable after its driving swing has completed.  It
      // may therefore be touched and confirmed by a later candle, as in Pine.
      zones[n].CreatedIndex=MathMax(h0,l0);
      zones[n].CreatedAt=rates[zones[n].CreatedIndex].time;
      zones[n].Top=rates[sources[z]].high;
      zones[n].Bottom=rates[sources[z]].low;
      zones[n].TouchIndex=-1;
      zones[n].Signalled=false;
   }

   if(drawObjects)
   {
      BoykaV3DeleteChartObjects("BoykaV3.Zone.");
      for(int z=0;z<ArraySize(zones);z++)
         BoykaV3DrawZone(zones[z],timeframe,z);
   }

   for(int z=0;z<ArraySize(zones);z++)
   {
      BoykaV3Zone zone=zones[z];
      // The current closed candle is the only one eligible to emit.  Earlier
      // candles establish a retrace and confirmation window, but never replay
      // historical alerts on EA attach/restart.
      for(int i=zone.CreatedIndex+1;i<=last;i++)
      {
         if((zone.IsBuy && rates[i].close<zone.Bottom) || (!zone.IsBuy && rates[i].close>zone.Top))
            break;
         if(zone.TouchIndex<0 && BoykaV3Touches(rates[i],zone))
            zone.TouchIndex=i;
         if(i!=last || zone.TouchIndex<0 || i-zone.TouchIndex>settings.ConfirmationWindowBars)
            continue;
         double atr=BoykaV3Atr(rates,i,settings.AtrLength);
         if(!BoykaV3Confirmation(rates,i,zone,atr,settings))
            continue;
         double entry=rates[i].close;
         double stop=zone.IsBuy ? zone.Bottom-atr*settings.StopBufferAtr : zone.Top+atr*settings.StopBufferAtr;
         double risk=zone.IsBuy ? entry-stop : stop-entry;
         if(risk<=_Point || (zone.IsBuy && !(stop<zone.Bottom && stop<entry))
            || (!zone.IsBuy && !(stop>zone.Top && stop>entry)))
            continue;
         signal.IsValid=true;
         signal.IsBuy=zone.IsBuy;
         signal.SetupType=zone.SetupType;
         signal.ZoneType=zone.ZoneType;
         signal.BarTime=rates[i].time;
         signal.Entry=entry;
         signal.StopLoss=stop;
         signal.TakeProfit1=zone.IsBuy ? entry+risk*2.0 : entry-risk*2.0;
         signal.TakeProfit2=zone.IsBuy ? entry+risk*3.0 : entry-risk*3.0;
         signal.TakeProfit3=zone.IsBuy ? entry+risk*settings.RewardRisk : entry-risk*settings.RewardRisk;
         signal.Strength=BoykaV3Strength(rates[i],zone,market,entry,stop);
         signal.Reason=(zone.IsBuy ? "BUY " : "SELL ")+zone.SetupType+" "+zone.ZoneType+" confirmed";
         if(drawObjects) BoykaV3DrawSignalLevels(signal);
         return true;
      }
   }
   return false;
}
#endif
