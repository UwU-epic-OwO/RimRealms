using System;

namespace RimDND;

// 2024 advancement thresholds and monster XP. The combat power anchors are RimDND tuning.
public static class Experience
{
    public const int Combat=50;
    // Ten qualifying hours at the existing 250-tick cadence. Scale the
    // payment too so a pawn who only works half a day still benefits.
    public const int ChecksToCap=100;
    public static int WorkRate(int level)=>level is <1 or >=20?0:Math.Max(level+1,2*(level-1));
    public static int WorkCap(int level)=>ChecksToCap*WorkRate(level);

    // Old formats counted work in tenths of the current XP units. Preserve
    // the actual amount earned even when the new daily allowance is lower.
    internal static int LegacyWorkToday(int value)=>(int)Math.Clamp(10L*value,0,2000);

    static readonly int[] thresholds={0,0,300,900,2700,6500,14000,23000,34000,48000,64000,
        85000,100000,120000,140000,165000,195000,225000,265000,305000,355000};
    public static int Cost(int level)=>level>=20?0:thresholds[level+1]-thresholds[level];
    public static int Total(int level)=>thresholds[level];

    // Convert full levels banked first, then preserve the fraction of the next level.
    public static int Migrate(int level,int bank)
    {
        if(level==0 || level>=20)return bank;
        int result=0;
        for(;level<20;level++){
            int old=600+90*(level-1);
            if(bank<old)return result+bank*Cost(level)/old;
            bank-=old;
            result+=Cost(level);
        }
        return result;
    }

    // CR 0, 1/8, 1/4, 1/2, then 1 to 30.
    static readonly int[] power={0,10,20,30,40,60,80,100,140,180,220,270,330,400,
        480,560,660,760,880,1000,1150,1300,1450,1600,1900,2200,2600,3100,3700,4400,5200,6200,7500,9000};
    static readonly int[] value={10,25,50,100,200,450,700,1100,1800,2300,2900,3900,5000,5900,
        7200,8400,10000,11500,13000,15000,18000,20000,22000,25000,33000,41000,50000,62000,75000,
        90000,105000,120000,135000,155000};
    static int Band(float combatPower,int level)
    {
        int i=0;
        while(i+1<power.Length && combatPower>=power[i+1])i++;
        return Math.Min(power.Length-1,i+(Math.Clamp(level,0,20)+1)/2);
    }
    public static int Defeat(float combatPower,int level=0)=>value[Band(combatPower,level)];
    public static string Rating(float combatPower,int level=0)=>Band(combatPower,level) switch {
        0=>"0",1=>"1/8",2=>"1/4",3=>"1/2",int n=>(n-3).ToString()
    };
    // Raid generation reserves the difference between this cost and the original pawn cost.
    public static float RaidCost(float combatPower,int level)=>Math.Max(combatPower,power[Band(combatPower,level)]);
}
