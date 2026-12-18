using System;
using UnityEngine;
using V=UnityEngine.Vector2;

public static class TrialChecks {
    static void Assert(bool ok,string message){
        if(!ok)throw new Exception("Campaign check failed: "+message);
    }
    public static void Run(){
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
        Assert(h.level==2&&h.stones==15&&h.Salvage(h.bag[0])&&stats.attack>26&&stats.crit>.06f&&stats.speed>3.82f&&stats.armor>0,"save roundtrip");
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
