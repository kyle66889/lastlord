using System;
using System.Collections.Generic;
using V = UnityEngine.Vector2;
using static UnityEngine.Mathf;

public sealed class Siege {
    public enum Phase { Ready, Fight, Choice, Won, Lost }
    public class Foe {
        public V p;
        public int type, lane;
        public float life, max, slow, fire, burn, hit, speed, offset, dist, bite, attack;
    }
    public class Post {
        public V p;
        public int level, kind;
        // Upgrade points spent on each of the tower's two directions (level = 1 + a + b).
        public int a, b;
        public float timer;
        // Level 0 is an empty build site; the player picks the kind when building there.
        public int Cost => level==0?Cheapest:level*50+30;
        public Post(int k,float x,float z){kind=k;p=new V(x,z);}
    }
    // The castle: a building on the field. Enemies that reach it crowd round and hack at it.
    public readonly V Gate;
    public const float Wall=1.1f;
    public static float[] Bite={4,4,17,66};
    // Early waves hit the castle softer, so a new player can leave it to fetch gold: wave 1 bites
    // at Soft of full strength, rising by Rise per wave to full strength.
    public static float Soft=.35f,Rise=.13f;
    float Ramp=>Min(1,Soft+Rise*(wave-1));
    // Tower kinds: arrow, cannon, frost, fire.
    public static readonly int[] Price={40,90,55,70};
    public static int Cheapest=>40;
    // Gold coins dropped by slain enemies and spat out by the gold mines: they bounce, roll and
    // settle, and are picked up when the hero walks close (she pulls in coins within Reach).
    public class Loot {public V p,v;public float h,vh,age,spin;public int value,source=-1;}
    public readonly List<Loot> loot=new List<Loot>();
    public const float Reach=1.7f;
    public static int[] Drops={4,5,30,90};
    public int picked;
    public readonly V[] mines={new V(-3.55f,-3.4f),new V(4.42f,1.26f),new V(-3.44f,7.45f)};
    public readonly int[] rates={5,10,20};
    public Post[] towers={new Post(0,3.92f,3.6f),new Post(1,3.78f,-2.15f),new Post(2,4.05f,-5.45f),new Post(3,-3.96f,3.65f)};
    public readonly List<Foe> enemies=new List<Foe>();
    readonly Stack<Foe> pool=new Stack<Foe>();
    // The player's archer hero. Walks where the stick points, mines at the carts, builds by
    // standing on a marker and shoots the nearest enemy in range on its own.
    public V lord=new V(-1.92f,-3.56f);
    public const float Range=4.6f,BuildTime=.9f,SkillTime=18;
    public float face=-1,draw=9,build,skill;
    public V aim;
    public Phase phase;
    public int map,wave,kills,xp,goal=16,gate=500,left;
    public float ore=80,wait=15,hurt,clock;
    public int[] options={0,1,2}, perks=new int[6];
    public bool Fusion => perks[0]>0 && perks[1]>0;
    public string[] skills={"寒冰","连射","锻钢","精炼","急速","筑城"};
    public string[] desc={"攻击减速敌人","射手与箭塔额外射击","全部伤害 +20%","金矿产量 +35%","攻击速度 +20%","修复 180，城门上限 +100"};
    public int Hp => 500+stats.armor+perks[5]*100;
    public Action<V,V,int> shot;
    public Action<V,int> burst;
    float spawn, bow, blast;
    int serial;
    Random random;
    // Second-stage pressure: tougher troops and extra soldiers per wave.
    public static float Tough=1.6f;public static int Extra=2;
    public static float Tower=1,Health=1.4f,Growth=.06f;
    public static readonly string[] Names={"青松峡谷","赤枫双隘"};
    // Campaign difficulty: enemy health multiplier for later stages on the same battlefield.
    public float hard=1;
    public readonly int stage;
    public bool Intro=>stage==0;
    public int Waves=>Campaign.Waves[stage];
    public int Cap=>Campaign.Caps[stage];
    public int Kinds=>Min(4,stage+1);
    public int Count(int w)=>Intro?(w<=1?6:w==2?10:13):(w<=1?10:14+w*3)+map*Extra;
    readonly Armory.Stats stats;
    public Siege(int level,Armory hero=null,int seed=42){
        stage=level;map=Campaign.Stages[level].map;hard=Campaign.Stages[level].hard;
        stats=(hero??new Armory()).Attributes();gate=Hp;
        if(Intro){ore=40;wait=10;goal=10;}
        random=new Random(seed);
        Gate=map==1?new V(0,-5.2f):Art(245,560);
        if(map==1)Maple();else Bend();
        marks=new float[paths.Length][];
        for(int i=0;i<paths.Length;i++){
            marks[i]=new float[paths[i].Length];
            for(int j=1;j<paths[i].Length;j++)marks[i][j]=marks[i][j-1]+V.Distance(paths[i][j-1],paths[i][j]);
        }
    }
    // Field position of a pixel on the 941 x 1672 background painting (see Frontier.Art).
    public static V Art(float x,float y)=>new V((x-470.5f)/78.4f,9-(y-236)/64.4f);
    // Crimson Maple Twin Passes: the painting is mirrored, so the mine and cart sit on the right.
    // Troops leave the cave, split along both edges of the clearing, take the two side trails and
    // merge at the fork above the gate road. Elites and the boss march straight down the middle.
    public V[][] paths;
    float[][] marks;
    void Maple(){
        mines[0]=Art(720,1000);mines[1]=Art(120,760);mines[2]=Art(740,336);
        towers[0].p=Art(300,700);towers[3].p=Art(640,700);
        towers[1].p=Art(230,960);towers[2].p=Art(300,1180);
        lord=Art(600,1040);
        float[] side={470,195, 395,240, 300,320, 215,420, 165,500, 150,537, 240,566, 360,600, 440,632, 468,668};
        float[] middle={470,195, 470,420, 470,600, 468,668};
        float[] tail={474,760, 477,1000, 474,1325};
        paths=new[]{Trail(side,tail,false),Trail(side,tail,true),Trail(middle,tail,false)};
    }
    // Offset each track perpendicular to the painted road.
    void Bend(){
        mines[0]=Art(150,769);mines[1]=Art(806,1040);mines[2]=Art(230,1350);
        towers[0].p=Art(343,871);towers[1].p=Art(670,721);
        towers[2].p=Art(640,1160);towers[3].p=Art(196,1044);
        lord=Art(507,834);
        V[] line={Art(-48,1180),Art(170,1210),Art(260,1205),Art(351,1176),
            Art(433,1120),Art(493,1052),Art(526,975),Art(532,892),Art(512,805),
            Art(468,728),Art(400,662),Art(326,606)};
        paths=new V[5][];
        for(int lane=0;lane<5;lane++){
            paths[lane]=new V[line.Length];
            for(int j=0;j<line.Length;j++){
                V dir=(line[Min(j+1,line.Length-1)]-line[Max(0,j-1)]).normalized;
                paths[lane][j]=line[j]+new V(-dir.y,dir.x)*((lane-2)*.33f);
            }
        }
    }
    static V[] Trail(float[] head,float[] tail,bool mirror){
        var list=new List<V>();
        for(int i=0;i<head.Length;i+=2)list.Add(Art(mirror?941-head[i]:head[i],head[i+1]));
        for(int i=0;i<tail.Length;i+=2)list.Add(Art(tail[i],tail[i+1]));
        return list.ToArray();
    }
    public float Length(int lane)=>marks[lane][marks[lane].Length-1];
    public V Along(int lane,float d){
        var p=paths[lane];var m=marks[lane];
        for(int j=1;j<p.Length;j++)if(d<=m[j]||j==p.Length-1)
            return V.Lerp(p[j-1],p[j],Clamp01((d-m[j-1])/Max(.001f,m[j]-m[j-1])));
        return p[p.Length-1];
    }
    public int Near(){
        int at=-1;float d=1.78f;
        for(int i=0;i<=4;i++){
            float r=V.Distance(lord,i==4?Gate:towers[i].p);
            if(r<d){at=i;d=r;}
        }
        return at;
    }
    public bool CanBuy(int i)=>i==4?!Intro&&ore>=40&&gate<Hp:i>=0&&towers[i].level<Cap&&ore>=(towers[i].level==0?Cheapest:towers[i].Cost);
    public bool Empty(int i)=>i>=0&&i<4&&towers[i].level==0;
    // Builds a tower of the chosen kind on the empty site the hero is standing on.
    public bool Build(int kind){
        int i=Near();if(kind<0||kind>=Kinds||!Empty(i)||ore<Price[kind])return false;
        ore-=Price[kind];towers[i].kind=kind;towers[i].level=1;towers[i].a=towers[i].b=0;
        burst?.Invoke(towers[i].p,3);return true;
    }
    // Repairs the castle while the hero stands at its repair ring.
    public bool Buy(){
        if(Intro||Near()!=4||ore<40||gate>=Hp)return false;
        ore-=40;gate=Min(Hp,gate+130);
        burst?.Invoke(lord,3);return true;
    }
    // Upgrades the built tower the hero stands beside one level in the chosen direction (0 or 1).
    public bool Upgrade(int path){
        int i=Near();if(i<0||i>3)return false;
        var t=towers[i];if(t.level==0||t.level>=Cap||path<0||path>(Intro?0:1)||ore<t.Cost)return false;
        ore-=t.Cost;t.level++;if(path==0)t.a++;else t.b++;
        burst?.Invoke(t.p,3);return true;
    }
    // The whole painting is walkable, up to about 24 px from its edges, so the hero can ride out
    // to where the enemies march in.
    public static V Bound(V p)=>new V(Clamp(p.x,-5.7f,5.7f),Clamp(p.y,-10.4f,10.4f));
    public void Pick(int i){
        if(phase!=Phase.Choice)return;
        int s=options[i];perks[s]++;if(s==5)gate=Min(Hp,gate+180);
        phase=Phase.Fight;
    }
    // Volley: an arrow storm on every enemy on the field.
    public void Cast(){
        if(skill>0||enemies.Count==0)return;
        skill=SkillTime;
        foreach(var e in enemies){
            e.life-=Fusion?105:66;e.hit=.14f;if(Fusion)e.slow=3;
            shot?.Invoke(lord,e.p,6);burst?.Invoke(e.p,2);
        }
    }
    public float pull;
    void Shoot(){
        bow-=dt;draw+=dt;
        float interval=Hero.Rate/(stats.haste*(1+.2f*perks[4]));
        float windup=Min(.23f,interval*.62f);
        if(bow>windup)return;
        Foe target=null;float best=Range;
        foreach(var e in enemies){
            float d=V.Distance(e.p,lord);
            if(e.life>0&&d<best){target=e;best=d;}
        }
        if(target==null){pull=0;return;}
        aim=target.p-lord;
        pull=Min(1,pull+dt/windup);
        if(bow>0||pull<.999f)return;
        bow=interval;draw=0;pull=0;
        if(Abs(aim.x)>.05f)face=Sign(aim.x);
        float dmg=stats.attack*(1+.2f*perks[2])*(random.NextDouble()<stats.crit?1.75f:1);
        int more=perks[1]+stats.extra;
        foreach(var e in enemies){
            if(e.life<=0||V.Distance(e.p,lord)>Range)continue;
            if(e!=target){if(more<1)continue;more--;}
            e.life-=dmg*(e==target?1:.68f);e.hit=.14f;
            if(perks[0]>0)e.slow=Max(e.slow,.42f);
            shot?.Invoke(lord,e.p,6);
        }
    }
    // Mines spit out a chunk every few seconds (faster the farther and riskier the mine) and
    // stop while a wolf rider is beside them. At most Heap chunks wait at each mine.
    public const int Chunk=6,Heap=10;
    public readonly float[] pop={1,1,1};
    public readonly bool[] raided=new bool[3];
    void Mine(){
        for(int i=0;i<3;i++){
            raided[i]=false;
            if(!Intro)foreach(var e in enemies)if(e.type==1&&V.Distance(e.p,mines[i])<1.9f){raided[i]=true;break;}
            if(raided[i])continue;
            pop[i]-=dt*rates[i]*(1+perks[3]*.35f)/Chunk;
            if(pop[i]>0)continue;
            pop[i]+=1;
            int waiting=0;foreach(var l in loot)if(l.source==i)waiting++;
            if(waiting>=Heap)continue;
            float a=(float)random.NextDouble()*6.283f;
            loot.Add(new Loot{p=mines[i]+new V(Cos(a),Sin(a))*.35f,v=new V(Cos(a),Sin(a))*(1+(float)random.NextDouble()*1.2f),
                vh=3.6f,value=Chunk,source=i,spin=(float)random.NextDouble()*360});
        }
    }
    void Drop(Foe e){
        int total=Drops[e.type],pieces=e.type==3?9:e.type==2?5:1;
        for(int i=0;i<pieces;i++){
            float a=(float)random.NextDouble()*6.283f,speed=1.2f+(float)random.NextDouble()*1.6f;
            loot.Add(new Loot{p=e.p,v=new V(Cos(a),Sin(a))*speed,vh=3.2f+(float)random.NextDouble()*1.4f,
                value=total/pieces+(i<total%pieces?1:0),spin=(float)random.NextDouble()*360});
        }
        if(loot.Count>160)loot.RemoveRange(0,loot.Count-160);
    }
    void Gather(){
        for(int i=loot.Count-1;i>=0;i--){
            var l=loot[i];l.age+=dt;
            // Bounce and roll to a stop.
            l.vh-=12*dt;l.h+=l.vh*dt;
            if(l.h<0){l.h=0;l.vh=-l.vh*.42f;if(l.vh<.6f)l.vh=0;l.v*=.7f;}
            l.p=Bound(l.p+l.v*dt);l.v*=1-Min(1,dt*(l.h>0?.4f:2.6f));
            l.spin+=l.v.magnitude*dt*260;
            float d=V.Distance(l.p,lord);
            if(l.age>.45f&&d<stats.reach){
                l.p=V.MoveTowards(l.p,lord,dt*(4+9*(1-d/stats.reach)));l.h=Max(l.h,.25f);
                if(d<.3f){ore+=l.value;picked+=l.value;loot.RemoveAt(i);}
            }
        }
    }
    // Tunable hero numbers, exposed for the balance simulator.
    public static class Hero{public static float Rate=.5f,Power=24;}
    void Spawn(){
        var e=pool.Count>0?pool.Pop():new Foe();
        int k=left==1&&wave==Waves?3:left==1&&wave==5?2:wave>=2&&serial%4==1?1:0;
        if(map==1){
            e.lane=k>=2?2:serial%2;serial++;e.offset=(float)random.NextDouble()*.36f-.18f;
            e.dist=0;e.p=Along(e.lane,0)+new V(e.offset,0);
        }else{
            e.lane=k>=2?2:((serial*3+2)%5);serial++;e.offset=(float)random.NextDouble()*.28f-.14f;
            e.dist=0;e.p=Along(e.lane,0)+new V(0,e.offset);
        }
        e.life=e.max=Intro?(k==3?1320:k==1?42:36+wave*12):(36+wave*13+wave*wave*1.32f)*(k==3?6.5f:k==2?4:k==1?.69f:1)*(Health+wave*Growth)*(map==1?Tough:1)*hard;
        e.type=k;e.hit=e.slow=e.fire=e.burn=e.bite=e.attack=0;e.speed=(.88f+.035f*wave)*(k==1?1.65f:k>=2?.71f:1);
        enemies.Add(e);left--;spawn=Intro?.72f:serial%5==0?1.43f:.19f;
    }
    // One tower volley. Base strength grows with level; each upgrade direction adds its own trait:
    // arrow  a: one more target per point       b: +35% damage and longer range
    // cannon a: +35% damage and a wider blast   b: +30% fire rate
    // frost  a: slows a whole area, for longer  b: +60% damage and +15% fire rate
    // fire   a: sets enemies burning            b: +25% damage and a wider burst
    void Fire(Post t){
        t.timer-=dt;if(t.timer>0)return;
        int k=t.kind,a=t.a,b=t.b;
        float range=4.75f+.16f*t.level+(k==0?.4f*b:0);
        Foe target=null;float best=999;
        foreach(var e in enemies){
            if(e.life<=0||V.Distance(e.p,t.p)>range)continue;
            float remaining=Length(e.lane)-e.dist;
            if(remaining<best){target=e;best=remaining;}
        }
        if(target==null)return;
        t.timer=(k==1?1.4f/(1+.3f*b):k==2?.76f/(1+.15f*b):.76f)/(1+.2f*perks[4]);
        float dmg=(k==1?27:k==2?10:15)*(1+.3f*(t.level-1))*Tower*(1+.2f*perks[2]);
        dmg*=k==0?1+.35f*b:k==1?1+.35f*a:k==2?1+.6f*b:1+.25f*b;
        float splash=k==1?1.65f+.3f*a:k==3?1.1f+.35f*b:k==2&&a>0?.9f+.3f*a:0;
        int more=k==0?perks[1]+a:0;
        foreach(var e in enemies){
            if(e.life<=0)continue;
            bool area=e!=target&&V.Distance(e.p,target.p)<splash;
            if(e!=target&&!area){
                if(more<1||V.Distance(t.p,e.p)>range)continue;
                more--;
            }
            e.life-=dmg*(e==target?1:.68f);e.hit=.14f;
            if(k==2)e.slow=Max(e.slow,1.6f+.5f*a);
            if(perks[0]>0)e.slow=Max(e.slow,.42f);
            if(k==3&&a>0){e.fire=Max(e.fire,1.5f+.5f*a);e.burn=Max(e.burn,14+10*a);}
            if(!area)shot?.Invoke(t.p,e.p,k);
        }
    }
    float dt;
    public void Step(float seconds,V move){
        if(phase!=Phase.Ready&&phase!=Phase.Fight)return;
        dt=seconds;clock+=dt;hurt-=dt;blast-=dt;skill=Max(0,skill-dt);
        move=V.ClampMagnitude(move,1);
        lord=Bound(lord+move*dt*stats.speed);
        V off=lord-Gate;if(off.magnitude<Wall)lord=Gate+(off.sqrMagnitude<1e-4f?V.down:off.normalized)*Wall;
        if(Abs(move.x)>.15f&&draw>.4f)face=Sign(move.x);
        // Stand still on the castle's repair ring to repair it; towers are built and upgraded
        // from the menus that open beside them.
        int site=Near();
        if(site==4&&CanBuy(4)&&move.sqrMagnitude<.01f){
            build+=dt;
            if(build>=BuildTime){Buy();build=0;}
        }else build=0;
        Mine();
        if(phase==Phase.Ready){
            wait-=dt;
            if(wait<=0){wave++;left=Count(wave);phase=Phase.Fight;spawn=0;}
        }
        if(left>0&&(spawn-=dt)<=0)Spawn();
        Shoot();
        Gather();
        foreach(var t in towers)if(t.level>0)Fire(t);
        if(Fusion&&blast<=0&&enemies.Count>0){
            blast=6;foreach(var e in enemies){e.slow=2;e.life-=52;burst?.Invoke(e.p,2);}
        }
        for(int i=enemies.Count-1;i>=0;i--){
            var e=enemies[i];e.hit-=dt;e.slow-=dt;e.fire-=dt;
            if(e.fire>0)e.life-=dt*e.burn;
            float step=e.speed*dt*(e.slow>0?.45f:1);bool end;
            if(map==1){e.dist+=step;e.p=Along(e.lane,e.dist)+new V(e.offset,0);end=e.dist>=Length(e.lane);}
            else{
                float stop=Length(e.lane)-Abs(e.offset)*2-(e.type>=2?.3f:0);
                e.dist=Min(stop,e.dist+step);
                e.p=Along(e.lane,e.dist)+new V(0,e.offset);end=false;
                if(e.dist>=stop){
                    e.bite+=dt*Bite[e.type]*Ramp;int d=(int)e.bite;
                    if(d>0){gate-=d;e.bite-=d;hurt=.3f;}
                    e.attack+=dt;
                }
            }
            if(e.life<=0||end){
                if(e.life<=0){kills++;xp++;burst?.Invoke(e.p,3);Drop(e);}
                else {gate-=e.type==3?1200:e.type==2?155:32;hurt=.4f;}
                enemies.RemoveAt(i);pool.Push(e);
            }
        }
        if(gate<=0){gate=0;phase=Phase.Lost;return;}
        if(phase==Phase.Fight&&left==0&&enemies.Count==0){
            if(wave==Waves){phase=Phase.Won;return;}
            phase=Phase.Ready;wait=6;
        }
        if(xp>=goal&&phase==Phase.Fight){
            xp-=goal;goal=Intro?20:goal+4;phase=Phase.Choice;
            for(int i=0;i<3;i++){
                int j;do{j=random.Next(Intro?3:6);}while(Array.IndexOf(options,j,0,i)>=0);
                options[i]=j;
            }
        }
    }
}
