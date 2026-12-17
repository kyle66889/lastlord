using System;
using System.Collections.Generic;
using V = UnityEngine.Vector2;
using static UnityEngine.Mathf;

public sealed class Siege {
    public enum Phase { Ready, Fight, Choice, Won, Lost }
    public class Foe {
        public V p;
        public int type, lane;
        public float life, max, slow, fire, hit, speed, offset, dist;
    }
    public class Post {
        public V p;
        public int level, kind;
        public float timer;
        // Level 0 is an empty build site, as in the Kingshot-style build markers.
        public int Cost => level==0?40:level*50+30;
        public Post(int k,float x,float z){kind=k;p=new V(x,z);}
    }
    public static readonly V Gate=new V(0,-8);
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
    public int map,wave,kills,xp,goal=16,gate=500,left,mine=-1,rank;
    public float ore=80,wait=15,hurt,clock;
    public int[] options={0,1,2}, perks=new int[6];
    public bool Fusion => perks[0]>0 && perks[1]>0;
    public string[] skills={"寒冰","连射","锻钢","精炼","急速","筑城"};
    public string[] desc={"攻击减速敌人","射手与箭塔额外射击","全部伤害 +20%","采矿效率 +35%","攻击速度 +20%","修复 180，城门上限 +100"};
    public int Hp => 500+perks[5]*100;
    public Action<V,V,int> shot;
    public Action<V,int> burst;
    float spawn, bow, blast;
    int serial;
    Random random;
    // Second-stage pressure: tougher troops and extra soldiers per wave.
    public static float Tough=1.6f;public static int Extra=2;
    public static float Tower=1,Health=1.4f,Growth=.06f;
    public static readonly string[] Names={"青松峡谷","赤枫双隘"};
    public Siege(int level,int growth=0,int seed=42){
        map=level;rank=growth;random=new Random(seed);
        if(map==1)Maple();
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
        marks=new float[3][];
        for(int i=0;i<3;i++){
            marks[i]=new float[paths[i].Length];
            for(int j=1;j<paths[i].Length;j++)marks[i][j]=marks[i][j-1]+V.Distance(paths[i][j-1],paths[i][j]);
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
    public bool CanBuy(int i)=>i==4?ore>=40&&gate<Hp:i>=0&&towers[i].level<5&&ore>=towers[i].Cost;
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
    public static V Bound(V p)=>new V(Clamp(p.x,-4.95f,4.95f),Clamp(p.y,-8,8.75f));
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
    void Shoot(){
        bow-=dt;draw+=dt;if(bow>0)return;
        Foe target=null;float best=Range;
        foreach(var e in enemies){
            float d=V.Distance(e.p,lord);
            if(e.life>0&&d<best){target=e;best=d;}
        }
        if(target==null)return;
        bow=Hero.Rate/(1+.2f*perks[4]);draw=0;aim=target.p-lord;
        if(Abs(aim.x)>.05f)face=Sign(aim.x);
        float dmg=Hero.Power*(1+.2f*perks[2])*(1+.05f*rank);
        int more=perks[1];
        foreach(var e in enemies){
            if(e.life<=0||V.Distance(e.p,lord)>Range)continue;
            if(e!=target){if(more<1)continue;more--;}
            e.life-=dmg*(e==target?1:.68f);e.hit=.14f;
            if(perks[0]>0)e.slow=Max(e.slow,.42f);
            shot?.Invoke(lord,e.p,6);
        }
    }
    // Tunable hero numbers, exposed for the balance simulator.
    public static class Hero{public static float Rate=.5f,Power=24;}
    void Spawn(){
        var e=pool.Count>0?pool.Pop():new Foe();
        int k=left==1&&wave==10?3:left==1&&wave==5?2:wave>=2&&serial%4==1?1:0;
        if(map==1){
            e.lane=k>=2?2:serial%2;serial++;e.offset=(float)random.NextDouble()*.36f-.18f;
            e.dist=0;e.p=Along(e.lane,0)+new V(e.offset,0);
        }else{
            e.lane=k>=2?2:((serial*3+2)%5);serial++;e.offset=(float)random.NextDouble()*.28f-.14f;
            e.p=new V(Road(9,e.lane)+e.offset,9);
        }
        e.life=e.max=(36+wave*13+wave*wave*1.32f)*(k==3?6.5f:k==2?4:k==1?.69f:1)*(Health+wave*Growth)*(map==1?Tough:1);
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
        dt=seconds;clock+=dt;hurt-=dt;blast-=dt;skill=Max(0,skill-dt);
        move=V.ClampMagnitude(move,1);
        lord=Bound(lord+move*dt*3.8f);
        if(Abs(move.x)>.15f&&draw>.4f)face=Sign(move.x);
        // Stand still on a build marker to build or upgrade.
        int site=Near();
        if(site>=0&&CanBuy(site)&&move.sqrMagnitude<.01f){
            build+=dt;
            if(build>=BuildTime){Buy();build=0;}
        }else build=0;
        mine=-1;
        for(int i=0;i<3;i++)if(V.Distance(lord,mines[i])<1.48f)mine=i;
        if(mine>=0){
            foreach(var e in enemies)if(e.type==1&&V.Distance(e.p,lord)<1.75f){mine=-2;break;}
            if(mine>=0)ore+=rates[mine]*dt*(1+perks[3]*.35f);
        }
        if(phase==Phase.Ready){
            wait-=dt;
            if(wait<=0){wave++;left=(wave==1?10:14+wave*3)+map*Extra;phase=Phase.Fight;spawn=0;}
        }
        if(left>0&&(spawn-=dt)<=0)Spawn();
        Shoot();
        for(int i=0;i<4;i++){
            var t=towers[i];if(t.level==0)continue;
            Attack(t.p,i,4.75f+.16f*t.level,(i==1?27:i==2?10:15)*(1+.67f*(t.level-1))*Tower,ref t.timer);
        }
        if(Fusion&&blast<=0&&enemies.Count>0){
            blast=6;foreach(var e in enemies){e.slow=2;e.life-=52;burst?.Invoke(e.p,2);}
        }
        for(int i=enemies.Count-1;i>=0;i--){
            var e=enemies[i];e.hit-=dt;e.slow-=dt;e.fire-=dt;
            if(e.fire>0)e.life-=dt*23;
            float step=e.speed*dt*(e.slow>0?.45f:1);bool end;
            if(map==1){e.dist+=step;e.p=Along(e.lane,e.dist)+new V(e.offset,0);end=e.dist>=Length(e.lane);}
            else{float z=e.p.y-step;e.p=new V(Road(z,e.lane)+e.offset,z);end=z<=-7.85f;}
            if(e.life<=0||end){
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

