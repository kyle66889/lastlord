using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

[Serializable]
public sealed class Gear {
    public int slot,quality,plus,bonus;
    public bool worn;
    public static readonly string[] Slots={"头部","身体","武器","脚部"};
    static readonly string[] Names={"王冠","战甲","长弓","战靴"};
    static readonly string[] Prefix={"新兵","猎人","追风","王室","星火"};
    static readonly string[] Grades={"普通","优秀","稀有","史诗","传说"};
    public static readonly int[] Colors={0xE8EBF3,0x89EF91,0x79CFFF,0xDD9AFF,0xFFB54B};
    public int Color=>Colors[quality];
    public string Name=>Prefix[quality]+Names[slot]+" +"+plus;
    public int Value=>RoundToInt((slot==1?40:slot==2?4:2)*(1+quality*.65f)*(1+.12f*plus));
    public int Cost=>5+plus*3;
    public int Salvage=>3+quality*3+plus*2;
    public string Stats{
        get{
            string main=slot==0?"暴击 +"+Value+"%":slot==1?"城防 +"+Value:slot==2?"攻击 +"+Value:"移速 +"+Value+"%";
            if(quality>0)main+=bonus==0?" · 攻速 +"+(quality*2)+"%":" · 攻击 +"+quality;
            if(quality>=2)main+=" · 拾取 +10%";
            if(quality>=3)main+=" · 暴击 +3%";
            if(quality==4)main+=" · 连射 +1";
            return Grades[quality]+"  "+main;
        }
    }
    public static Gear Roll(int stage,bool first,System.Random rng){
        int roll=rng.Next(100),q=roll<45?0:roll<75?1:roll<93?2:roll<99?3:4;
        int slot=rng.Next(100)<40?new[]{2,3,1,0,2,1}[stage]:rng.Next(4);
        return new Gear{slot=slot,quality=first?Max(1,q):q,bonus=rng.Next(2)};
    }
}

[Serializable]
public sealed class Armory {
    public int level=1,xp,stones;
    public List<Gear> bag=new List<Gear>();
    public int Need=>100+30*(level-1);
    public Gear Worn(int slot)=>bag.Find(g=>g.slot==slot&&g.worn);
    public void Equip(Gear g){
        var old=Worn(g.slot);
        if(old!=null)old.worn=false;
        g.worn=true;
    }
    public bool Enhance(Gear g){
        if(g.plus>=10||stones<g.Cost)return false;
        stones-=g.Cost;g.plus++;return true;
    }
    public bool Salvage(Gear g){
        if(g.worn||!bag.Remove(g))return false;
        stones+=g.Salvage;return true;
    }
    public void Grant(int amount,int material,Gear drop){
        bag.Add(drop);stones+=material;GainXp(amount);
    }
    public void GainXp(int amount){
        xp+=amount;
        while(level<50&&xp>=Need){xp-=Need;level++;}
        if(level==50)xp=0;
    }
    public struct Stats {
        public int attack,armor,extra;
        public float crit,speed,haste,reach;
    }
    public const float WalkSpeed=2.4f,MountedSpeed=3.8f;
    public Stats Attributes(){
        int n=level-1;
        var a=new Stats{attack=RoundToInt(Siege.Hero.Power)+2*n,speed=WalkSpeed+.01f*n,crit=.05f+.002f*n,haste=1+.006f*n,reach=Siege.Reach};
        foreach(var g in bag){
            if(!g.worn)continue;
            if(g.slot==0)a.crit+=g.Value*.01f;
            if(g.slot==1)a.armor+=g.Value;
            if(g.slot==2)a.attack+=g.Value;
            if(g.slot==3)a.speed*=1+g.Value*.01f;
            if(g.bonus==0)a.haste+=.02f*g.quality;else a.attack+=g.quality;
            if(g.quality>=2)a.reach+=Siege.Reach*.1f;
            if(g.quality>=3)a.crit+=.03f;
            if(g.quality==4)a.extra++;
        }
        return a;
    }
}
