using System;
using System.Collections.Generic;
using V = UnityEngine.Vector2;
using static UnityEngine.Mathf;

public sealed class Siege {
    public enum Phase { Ready, Fight, Choice, Won, Lost }
    public class Foe {
        public V p;
        public int type, lane;
        public float life, max, slow, fire, hit, speed, offset;
    }
    public class Post {
        public V p;
        public int level=1, kind, station=-1;
        public float timer, cooldown;
        public int Cost => level*50+30;
        public Post(int k,float x,float z){kind=k;p=new V(x,z);}
    }
    public static readonly V Gate=new V(0,-8);
    public readonly V[] mines={new V(-3.55f,-3.4f),new V(4.42f,1.26f),new V(-3.44f,7.45f)};
    public readonly int[] rates={5,10,20};
    public Post[] towers={new Post(0,3.92f,3.6f),new Post(1,3.78f,-2.15f),new Post(2,4.05f,-5.45f),new Post(3,-3.96f,3.65f)};
    public Post[] heroes={new Post(0,0,3.22f),new Post(1,2,1),new Post(2,-2,2)};
    public readonly List<Foe> enemies=new List<Foe>();
    readonly Stack<Foe> pool=new Stack<Foe>();
    public V lord=new V(-1.92f,-3.56f);
    public Phase phase;
    public int map,wave,kills,xp,goal=16,gate=500,left,mine=-1,rank;
    public float ore=80,wait=8,hurt,clock;
    public bool mounted;
    public int[] options={0,1,2}, perks=new int[6];
    public bool Fusion => perks[0]>0 && perks[1]>0;
    public string[] skills={"寒冰","连射","锻钢","精炼","急速","筑城"};
    public string[] desc={"攻击减速敌人","射手与箭塔额外射击","全部伤害 +20%","采矿效率 +35%","攻击速度 +20%","修复 180，城门上限 +100"};
    public int Hp => 500+perks[5]*100;
    public Action<V,V,int> shot;
    public Action<V,int> burst;
    float spawn, lordCD, blast;
    int serial;
    Random random;
    public Siege(int level,int growth=0,int seed=42){
        map=level;rank=growth;random=new Random(seed);
        Place(1,towers[3].p);
        Place(2,towers[0].p);
    }
    // Fan out beyond the cave, then approach the narrow castle path.
    public float Road(float z,int lane){
        float width=Lerp(.35f,2.97f,Clamp01((z-1.15f)/3.8f))*Lerp(1,.35f,Clamp01((z-7)/2));
        return (lane-2)*.5f*width;
    }
    public int Near(){
        int at=-1;float d=1.78f;
        for(int i=0;i<=4;i++){
            float r=V.Distance(lord,i==4?Gate:towers[i].p);
            if(r<d){at=i;d=r;}
        }
        return at;
    }
    public bool Buy(){
        int i=Near(); if(i<0)return false;
        if(i==4){
            if(ore<40||gate>=Hp)return false;
            ore-=40;gate=Min(Hp,gate+130);
        }else{
            var t=towers[i];
            if(ore<t.Cost||t.level==5)return false;
            ore-=t.Cost;t.level++;
        }
        burst?.Invoke(lord,3);return true;
    }
    public void Place(int i,V p){
        var h=heroes[i];h.station=-1;h.p=Bound(p);
        for(int j=0;j<4;j++)if(V.Distance(p,towers[j].p)<1.12f){
            foreach(var other in heroes)if(other.station==j){other.station=-1;other.p=towers[j].p+V.down*1.24f;}
            h.station=j;h.p=towers[j].p;break;
        }
    }
    public static V Bound(V p)=>new V(Clamp(p.x,-4.95f,4.95f),Clamp(p.y,-8,8.75f));
    public void Pick(int i){
        if(phase!=Phase.Choice)return;
        int s=options[i];perks[s]++;if(s==5)gate=Min(Hp,gate+180);
        phase=Phase.Fight;
    }
    public void Cast(int i){
        var h=heroes[i];if(h.cooldown>0||enemies.Count==0)return;
        h.cooldown=18;
        foreach(var e in enemies){
            if(i==0){e.slow=4;e.life-=22;}
            if(i==1&&V.Distance(h.p,e.p)<4.7f){e.fire=5;e.life-=112;}
            if(i==2){e.life-=Fusion?105:66;if(Fusion)e.slow=3;}
            if(i!=1||e.fire>0)burst?.Invoke(e.p,i);
        }
    }
    void Spawn(){
        var e=pool.Count>0?pool.Pop():new Foe();
        int k=left==1&&wave==10?3:left==1&&wave==5?2:wave>=2&&serial%4==1?1:0;
        e.lane=k>=2?2:((serial*3+2)%5);serial++;e.offset=(float)random.NextDouble()*.28f-.14f;
        e.p=new V(Road(9,e.lane)+e.offset,9);
        e.life=e.max=(36+wave*13+wave*wave*1.32f)*(k==3?6.5f:k==2?4:k==1?.69f:1)*(1.8f+wave*.08f);
        e.type=k;e.hit=e.slow=e.fire=0;e.speed=(.88f+.035f*wave)*(k==1?1.65f:k>=2?.71f:1);
        enemies.Add(e);left--;spawn=serial%5==0?1.43f:.19f;
    }
    void Attack(V p,int kind,float range,float power,ref float timer,int extra=-1){
        timer-=dt;if(timer>0)return;
        Foe target=null;float best=999;
        foreach(var e in enemies){
            if(e.life<=0||V.Distance(e.p,p)>range)continue;
            float score=e.p.y-((kind==6||extra==2)&&e.type==1?30:0);
            if(score<best){target=e;best=score;}
        }
        if(target==null)return;
        timer=(kind==1?1.4f:kind==5?1.1f:.76f)/(1+.2f*perks[4]);
        float dmg=power*(1+.2f*perks[2])*(kind>=4?1+.05f*rank:1);
        int more=(kind==0||kind==6)?perks[1]:0;
        foreach(var e in enemies){
            if(e.life<=0)continue;
            bool area=(kind==1||kind==5||kind==3)&&V.Distance(e.p,target.p)<(kind==3?1.1f:1.65f);
            if(e!=target&&!area){
                if(more<1||V.Distance(p,e.p)>range)continue;
                more--;
            }
            e.life-=dmg*(e==target?1:.68f);e.hit=.14f;
            if(kind==2||perks[0]>0)e.slow=Max(e.slow,kind==2?1.6f:.42f);
            if(extra==1)e.fire=2.5f;
            if(extra==0)e.slow=Max(e.slow,1);
            if(e==target||!area)shot?.Invoke(p,e.p,kind);
        }
    }
    float dt;
    public void Step(float seconds,V move){
        if(phase!=Phase.Ready&&phase!=Phase.Fight)return;
        dt=seconds;clock+=dt;hurt-=dt;blast-=dt;
        lord=Bound(lord+V.ClampMagnitude(move,1)*dt*(mounted?6.6f:3.3f));
        mine=-1;
        for(int i=0;i<3;i++)if(V.Distance(lord,mines[i])<1.48f)mine=i;
        if(mine>=0){
            foreach(var e in enemies)if(e.type==1&&V.Distance(e.p,lord)<1.75f){mine=-2;break;}
            if(mine>=0)ore+=rates[mine]*dt*(1+perks[3]*.35f);
        }
        if(phase==Phase.Ready){
            wait-=dt;
            if(wait<=0){wave++;left=14+wave*3;phase=Phase.Fight;spawn=0;}
        }
        if(left>0&&(spawn-=dt)<=0)Spawn();
        foreach(var h in heroes){
            h.cooldown=Max(0,h.cooldown-dt);
            if(h.station<0)Attack(h.p,h.kind+4,h.kind==0?1.85f:h.kind==1?3.8f:5.1f,h.kind==0?27:h.kind==1?23:19,ref h.timer);
        }
        for(int i=0;i<4;i++){
            var t=towers[i];int g=-1;
            foreach(var h in heroes)if(h.station==i)g=h.kind;
            Attack(t.p,i,4.75f+.16f*t.level,(i==1?27:i==2?10:15)*(1+.67f*(t.level-1))*(g<0?1:1.92f),ref t.timer,g);
        }
        Attack(lord,7,2.45f,12,ref lordCD);
        if(Fusion&&blast<=0&&enemies.Count>0){
            blast=6;foreach(var e in enemies){e.slow=2;e.life-=52;burst?.Invoke(e.p,2);}
        }
        int blocks=0;
        for(int i=enemies.Count-1;i>=0;i--){
            var e=enemies[i];e.hit-=dt;e.slow-=dt;e.fire-=dt;
            if(e.fire>0)e.life-=dt*23;
            bool block=heroes[0].station<0&&V.Distance(heroes[0].p,e.p)<1.6f&&blocks++<4;
            float z=e.p.y-e.speed*dt*(e.slow>0?.45f:1)*(block?.13f:1);
            e.p=new V(Road(z,e.lane)+e.offset,z);
            if(e.life<=0||z<=-7.85f){
                if(e.life<=0){kills++;xp++;burst?.Invoke(e.p,3);}
                else {gate-=e.type==3?1200:e.type==2?155:32;hurt=.4f;}
                enemies.RemoveAt(i);pool.Push(e);
            }
        }
        if(gate<=0){gate=0;phase=Phase.Lost;return;}
        if(phase==Phase.Fight&&left==0&&enemies.Count==0){
            if(wave==10){phase=Phase.Won;return;}
            phase=Phase.Ready;wait=6;
        }
        if(xp>=goal&&phase==Phase.Fight){
            xp-=goal;goal+=4;phase=Phase.Choice;
            for(int i=0;i<3;i++){
                int j;do{j=random.Next(6);}while(Array.IndexOf(options,j,0,i)>=0);
                options[i]=j;
            }
        }
    }
}

