using System;
using UnityEngine;
using V=UnityEngine.Vector2;

public static class TrialChecks {
    static void Assert(bool ok,string message){
        if(!ok)throw new Exception("Campaign check failed: "+message);
    }
    public static void Run(){
        var p=new Profile();
        const int today=20261218;
        Assert(!p.Enter(0,today)&&p.CheckIn(today)&&!p.CheckIn(today),"daily check-in");
        Assert(!p.Enter(1,today)&&p.remaining==10,"locked stage");
        for(int j=0;j<10;j++)Assert(p.Enter(0,today),"attempt");
        Assert(!p.Enter(0,today)&&!p.CheckIn(today)&&!p.CheckIn(today-1),"daily cap");
        Assert(p.CheckIn(today+1)&&p.Enter(0,today+1)&&!p.Enter(0,today+2),"new day");
        Assert(p.CheckIn(today+2)&&p.remaining==10,"no rollover");
        Assert(Campaign.Stars(199,500)==1&&Campaign.Stars(200,500)==2&&Campaign.Stars(400,500)==3,"thresholds");
        var roll=new System.Random(17);
        p.stars[0]=1;
        Assert(p.Claim(0,1,roll,out _,out _)==null&&p.Pending(0),"unearned chest");
        Assert(p.Claim(0,0,roll,out _,out _)!=null&&!p.Pending(0)&&p.Enter(0,today+2),"one star");
        int before=p.hero.xp,stones=p.hero.stones,level=p.hero.level;
        p.Win(0,3,out bool replay);
        Assert(!replay&&p.hero.xp==before&&p.hero.level==level&&p.Pending(0),"first three stars");
        Assert(p.Enter(0,today+2)&&p.remaining==8,"replay ticket");
        p.Win(0,1,out replay);
        Assert(replay&&p.hero.xp==before+Campaign.ReplayXp&&p.hero.stones==stones&&p.hero.bag.Count==1,"xp only");
        Assert(p.stars[0]==3&&p.openedChests[0]==1,"preserve stars and chests");
        p.Win(0,3,out replay);
        Assert(!replay&&p.hero.xp==before+Campaign.ReplayXp,"no duplicate payout");
        Assert(p.Claim(0,2,roll,out _,out _)!=null&&p.Claim(0,1,roll,out _,out _)!=null,"earn remaining tiers");
        Assert(!p.Pending(0)&&p.Claim(0,0,roll,out _,out _)==null&&p.hero.bag.Count==3&&p.hero.level>1,"unique rewards");
        p.hero.xp=p.hero.Need-5;level=p.hero.level;
        Assert(p.Enter(0,today+2),"replay after all chests");
        p.Win(0,3,out replay);
        Assert(replay&&p.hero.level==level+1&&p.hero.xp==Campaign.ReplayXp-5&&!p.Pending(0),"replay level up");
        while(p.remaining>0)Assert(p.Enter(0,today+2),"replay retry");
        Assert(!p.Enter(0,today+2)&&p.hero.xp==Campaign.ReplayXp-5,"daily replay limit");
        var h=new Armory();var rng=new System.Random(13);
        var item=Gear.Roll(0,true,rng);
        Assert(item.quality>=1,"first clear");
        h.Grant(100,20,item);h.Equip(item);
        Assert(h.level==2&&h.Enhance(item)&&!h.Salvage(item),"equip/enhance");
        for(int i=0;i<4;i++){
            var g=new Gear{slot=i,quality=2};h.bag.Add(g);h.Equip(g);
        }
        h=JsonUtility.FromJson<Armory>(JsonUtility.ToJson(h));
        var stats=h.Attributes();
        Assert(h.level==2&&h.stones==15&&h.Salvage(h.bag[0])&&stats.attack>26&&stats.crit>.06f&&stats.speed>Armory.WalkSpeed+.01f&&stats.armor>0,"save roundtrip");
        var walker=new Siege(0);var start=walker.lord;
        for(int i=0;i<60;i++)walker.Step(1f/60,V.right);
        Assert(Mathf.Abs(V.Distance(start,walker.lord)-Armory.WalkSpeed)<.001f,"walking speed");
        var veteran=new Armory{level=50};
        veteran.bag.Add(new Gear{slot=3,quality=4,plus=10,worn=true});
        Assert(veteran.Attributes().speed<Armory.MountedSpeed,"reserve mounted speed");
        for(int i=0;i<Campaign.Stages.Length;i++){
            var test=new Siege(i,h);
            test.lord=test.towers[0].p;test.ore=10000;
            Assert(test.gate>500&&!test.Build(test.Kinds)&&test.Build(test.Kinds-1),"tower unlock");
            for(int j=1;j<test.Cap;j++)Assert(test.Upgrade(0),"upgrade");
            Assert(!test.Upgrade(0),"cap");
        }
        for(int seed=0;seed<20;seed++)for(int mode=0;mode<=2;mode++){
            var s=new Siege(0,null,seed);int choices=0;bool boss=false;
            Assert(s.ore==40&&s.Waves==3&&s.Cap==2&&s.Kinds==1,"intro");
            for(int t=0;t<6000&&s.phase!=Siege.Phase.Won&&s.phase!=Siege.Phase.Lost;t++){
                if(s.phase==Siege.Phase.Choice){choices++;s.Pick(seed%3);}
                var move=V.zero;
                if(mode>0){
                    var tower=s.towers[0];
                    var dest=tower.level==1&&s.ore<tower.Cost?s.mines[0]:tower.level==2?Siege.Art(503,838):tower.p;
                    if(s.Near()==0){
                        if(tower.level==0)s.Build(0);
                        else if(tower.level==1&&s.ore>=tower.Cost)s.Upgrade(0);
                    }
                    move=dest-s.lord;if(move.magnitude<.14f)move=V.zero;
                    if(mode==2&&(s.enemies.Count>=5||boss))s.Cast();
                }
                s.Step(1f/30,move.normalized);
                foreach(var e in s.enemies)if(e.type==3)boss=true;
            }
            Debug.Log($"BALANCE seed={seed} mode={mode} wave={s.wave} kills={s.kills} time={s.clock:F1} hp={s.gate} choices={choices} {s.phase}");
            if(mode>0)Assert(s.phase==Siege.Phase.Won&&s.kills==29&&boss&&choices==1,"first stage");
        }
    }
}
