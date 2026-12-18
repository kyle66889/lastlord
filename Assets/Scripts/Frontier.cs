using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Battlefield renderer: the painted valley (Bend.png) is the ground layer and every unit,
// tower and effect is a camera-facing card or lit mesh placed in the same 3D scene.
public partial class Frontier:MonoBehaviour {
    Camera cam;
    Siege game;
    Texture2D royal,atlas,ui,coinIcon;
    Texture2D[] grounds;
    Shader cutout;
    Material enemyRing,rangeRing,plotMat,route;
    Material paper,ink,shade,ring,foot,glow,chill,flash;
    Mesh quad,orb,gem,shaft,head,fletch;
    Material crystal,brass,wood,steel,feather,plain;
    Mesh[] tiles=new Mesh[16];
    MaterialPropertyBlock tint;
    static Color32 Hue(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    // Riders.png: mounted directions, red army, towers, buildings and portraits.
    static readonly Rect[] cells={
        new Rect(36,10,230,276),new Rect(379,9,188,285),new Rect(664,12,252,270),new Rect(991,10,207,278),
        new Rect(34,347,256,240),new Rect(342,355,249,223),new Rect(626,330,286,254),new Rect(928,338,315,251),
        new Rect(55,634,217,298),new Rect(362,629,216,305),new Rect(673,628,222,305),new Rect(994,614,213,314),
        new Rect(31,948,263,295),new Rect(335,965,271,266),new Rect(668,996,240,218),new Rect(948,951,291,291)
    };
    // UI pieces in Ui.png (512 x 256), cut from the concept art.
    static readonly Rect pauseUV=new Rect(200,0,76,66),oreUV=new Rect(280,0,52,44),
        shieldUV=new Rect(336,0,40,41),arrowUV=new Rect(380,0,38,44),archerUV=new Rect(210,80,160,160);
    static Rect UV(Rect r,float w,float h)=>new Rect(r.x/w,1-r.yMax/h,r.width/w,r.height/h);
    Material Sheet(Texture tex,int mode=0,int color=0xffffff,float alpha=1){
        var mat=new Material(cutout){mainTexture=tex};
        Color c=Hue(color);c.a=alpha;mat.SetColor("_Tint",c);mat.SetFloat("_Mode",mode);return mat;
    }
    // Built in code: CreatePrimitive would try to add colliders, and physics is stripped from the player.
    static Mesh Quad(){
        var m=new Mesh();
        m.vertices=new[]{new Vector3(-.5f,-.5f),new Vector3(.5f,-.5f),new Vector3(-.5f,.5f),new Vector3(.5f,.5f)};
        m.uv=new[]{new V(0,0),new V(1,0),new V(0,1),new V(1,1)};
        m.triangles=new[]{0,3,1,3,0,2};m.RecalculateNormals();return m;
    }
    static Mesh Ball(int rings=8,int sides=12){
        var verts=new List<Vector3>();var tris=new List<int>();
        for(int r=0;r<=rings;r++)for(int s=0;s<=sides;s++){
            float a=PI*r/rings,b=2*PI*s/sides;
            verts.Add(new Vector3(Sin(a)*Cos(b),Cos(a),Sin(a)*Sin(b))*.5f);
        }
        for(int r=0;r<rings;r++)for(int s=0;s<sides;s++){
            int i=r*(sides+1)+s,j=i+sides+1;
            tris.AddRange(new[]{i,i+1,j,j,i+1,j+1});
        }
        var m=new Mesh();m.SetVertices(verts);m.SetTriangles(tris,0);m.RecalculateNormals();return m;
    }
    void LoadArt(){
        tint=new MaterialPropertyBlock();
        cam=gameObject.AddComponent<Camera>();cam.orthographic=true;
        cam.transparencySortMode=TransparencySortMode.Orthographic;
        cam.transform.rotation=Quaternion.Euler(45,0,0);
        cam.transform.position=-cam.transform.forward*60;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Hue(0x0A1A36);
        gameObject.AddComponent<AudioListener>();
        royal=Resources.Load<Texture2D>("Royal");atlas=Resources.Load<Texture2D>("Riders");ui=Resources.Load<Texture2D>("Ui");coinIcon=Resources.Load<Texture2D>("Coin");
        cutout=Resources.Load<Shader>("Cutout");
        quad=Quad();orb=Ball();
        grounds=new[]{Resources.Load<Texture2D>("Bend"),Resources.Load<Texture2D>("Maple")};
        paper=Sheet(grounds[0]);ink=Sheet(atlas);
        shade=Sheet(null,1,0x291909,.54f);ring=Sheet(null,2,0x54EBFF);
        enemyRing=Sheet(null,4,0xff5666,.88f);
        rangeRing=Sheet(null,5,0xffdf8c,.52f);
        plotMat=Sheet(null,6);
        route=Sheet(null,7,0xff4837,.77f);
        foot=Sheet(null,2,0xFFED63);glow=Sheet(null,3);chill=Sheet(atlas,0,0x80DDFF);
        flash=Sheet(atlas,0,0xFF8877);
        for(int i=0;i<16;i++){
            Mesh m=Instantiate(quad);var uv=m.uv;Rect r=UV(cells[i],1254,1254);
            for(int j=0;j<uv.Length;j++)uv[j]=r.position+V.Scale(uv[j],r.size);
            m.uv=uv;tiles[i]=m;
        }
        // Faceted rotating crystals and launched metal shells use actual lit geometry.
        gem=new Mesh();var verts=new List<Vector3>();var indices=new List<int>();
        for(int i=0;i<6;i++){
            float a=i*PI/3,b=(i+1)*PI/3;
            var p=new Vector3(Cos(a)*.39f,0,Sin(a)*.39f);
            var q=new Vector3(Cos(b)*.39f,0,Sin(b)*.39f);
            verts.AddRange(new[]{Vector3.up,q,p,Vector3.down*.68f,p,q});
        }
        for(int i=0;i<verts.Count;i++)indices.Add(i);
        gem.vertices=verts.ToArray();gem.triangles=indices.ToArray();gem.RecalculateNormals();
        crystal=new Material(Resources.Load<Shader>("Facets"));
        crystal.SetColor("_Tint",Hue(0x6CEAFF));brass=new Material(crystal);brass.SetColor("_Tint",Hue(0xFFA828));
        crystal.renderQueue=3000;brass.renderQueue=3000;
        // Arrows are small lit 3D models: wooden shaft, steel head and two crossed feathers.
        shaft=Box(new Vector3(0,0,-.08f),new Vector3(.045f,.045f,.84f));
        head=Pyramid(.36f,.2f,.11f);
        fletch=Merge(Box(new Vector3(0,0,-.4f),new Vector3(.012f,.15f,.2f)),Box(new Vector3(0,0,-.4f),new Vector3(.15f,.012f,.2f)));
        wood=Tinted(0xA8743E);steel=Tinted(0xF2F6FF);feather=Tinted(0xE5463A);
        plain=Sheet(Texture2D.whiteTexture);
        BuildModels();
        BuildWorld();
    }
    Material Tinted(int color){var m=new Material(crystal);m.SetColor("_Tint",Hue(color));m.renderQueue=3000;return m;}
    static Mesh Box(Vector3 c,Vector3 size){
        var v=new List<Vector3>();var t=new List<int>();
        Vector3[] n={Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back};
        foreach(var f in n){
            Vector3 a=f.x!=0?Vector3.up:Vector3.right,b=Vector3.Cross(f,a);
            int i=v.Count;
            foreach(var (x,y) in new[]{(-1,-1),(1,-1),(1,1),(-1,1)})
                v.Add(c+Vector3.Scale(f*.5f+a*(x*.5f)+b*(y*.5f),size));
            t.AddRange(new[]{i,i+2,i+1,i,i+3,i+2});
        }
        var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();return m;
    }
    static Mesh Pyramid(float from,float length,float width){
        var tip=new Vector3(0,0,from+length);float w=width/2;
        var c=new[]{new Vector3(-w,-w,from),new Vector3(w,-w,from),new Vector3(w,w,from),new Vector3(-w,w,from)};
        var v=new List<Vector3>();
        for(int i=0;i<4;i++)v.AddRange(new[]{c[i],tip,c[(i+1)%4]});
        v.AddRange(new[]{c[0],c[1],c[2],c[0],c[2],c[3]});
        var t=new int[v.Count];for(int i=0;i<t.Length;i++)t[i]=i;
        var m=new Mesh();m.SetVertices(v);m.triangles=t;m.RecalculateNormals();return m;
    }
    static Mesh Merge(Mesh a,Mesh b){
        var m=new Mesh();m.CombineMeshes(new[]{new CombineInstance{mesh=a,transform=Matrix4x4.identity},new CombineInstance{mesh=b,transform=Matrix4x4.identity}});
        return m;
    }
    void Frame(){cam.orthographicSize=H/120f;}

    // ---- Coordinates -------------------------------------------------------------------------
    // Siege works in field units (x: -4.95..4.95, z: -8 gate .. 9 cave). The valley painting is
    // 941 x 1672; a field unit is 78.4 px across and 64.4 px deep on it (painted perspective).
    // The painting is shown 1.3x larger than the screen and the camera follows the hero,
    // clamped so the painting always covers the whole screen.
    const float ArtW=941,ArtH=1672,UnitX=78.4f,UnitZ=64.4f,Closer=1.3f;
    float view,offX,offY;
    float zoom=>view*ArtW/720;
    void Fit()=>view=Max(720/ArtW,H/ArtH)*Closer;
    // Keep the hall and lower bend in view at spawn.
    void Follow(float dt,bool snap=false){
        V hero=Art(game.lord);
        float x=Clamp(360-hero.x*view,720-ArtW*view,0),y=Clamp(H*.54f-hero.y*view,H-ArtH*view,0);
        float k=snap?1:1-Exp(-dt*5);
        offX=Lerp(offX,x,k);offY=Lerp(offY,y,k);
    }
    V Art(V p)=>new V(ArtW/2+p.x*UnitX,236+(9-p.y)*UnitZ);
    V OnScreen(V art)=>new V(offX+art.x*view,offY+art.y*view);
    V Pixel(V p,float y=0)=>OnScreen(Art(p))-V.up*(y*60*zoom);
    V Ground(V q){
        float ax=(q.x-offX)/view,ay=(q.y-offY)/view;
        return Siege.Bound(new V((ax-ArtW/2)/UnitX,9-(ay-236)/UnitZ));
    }
    Vector3 Floor(V p){var q=Pixel(p);return new Vector3((q.x-360)/60,0,(H/2-q.y)*.023570226f);}
    Vector3 Face(V p,float depth)=>cam.transform.right*((p.x-360)/60)+cam.transform.up*((H/2-p.y)/60)+cam.transform.forward*depth;
    void Sprite(Mesh mesh,Material mat,V pos,float width,float height,float depth,float angle=0,MaterialPropertyBlock props=null){
        var pose=Matrix4x4.TRS(Face(pos,depth),cam.transform.rotation*Quaternion.Euler(0,0,angle),new Vector3(width/60,height/60,1));
        Graphics.DrawMesh(mesh,pose,mat,0,cam,0,props);
    }
    void LightAt(V p,float size,int color,float aspect=1){
        tint.SetColor("_Tint",Hue(color));Sprite(quad,glow,p,size,size*aspect,-24,0,tint);
    }
    float Depth(float y)=>(H/2-y)/60;
    // Draws a standing card whose feet touch the ground at p. Sizes are in base pixels.
    // turn scales the card's width: sweeping it from 1 to -1 reads as the figure turning round.
    void Unit(int tile,V p,float height,float lift=0,float roll=0,Material mat=null,bool flip=false,bool shadow=true,float layer=0,float turn=1){
        height*=zoom;lift*=zoom;
        V s=Pixel(p);float w=height*cells[tile].width/cells[tile].height;
        if(shadow)Sprite(quad,shade,s+new V(-w*.19f,-height*.055f),w*1.25f,height*.32f,Depth(s.y)+.035f);
        Sprite(tiles[tile],mat??ink,s-V.up*(height*.485f+lift),(flip?-w:w)*turn,height,Depth(s.y)-layer,roll);
    }
    // Contact shadow for a standing building w x h screen px: a soft wide pool under the whole
    // footprint and a darker core, nudged down-right away from the top-left sun.
    void Footprint(V p,float w,float h){
        V s=Pixel(p);float d=Depth(s.y);
        tint.SetColor("_Tint",new Color(.1f,.07f,.04f,.46f));
        Sprite(quad,shade,s+new V(w*.07f,-h*.07f),w*1.08f,h*.3f,d+.045f,0,tint);
        tint.SetColor("_Tint",new Color(.06f,.04f,.02f,.5f));
        Sprite(quad,shade,s+new V(w*.04f,-h*.06f),w*.78f,h*.17f,d+.04f,0,tint);
    }
    readonly int[] building={8,9,10,11};
    // ---- Build choices -----------------------------------------------------------------------
    // While the lord stands on an empty site the four towers stand round it in an arc, each on a
    // slowly turning stone pedestal, popping up one after another; tapping one builds it.
    float menuAge;
    static float Overshoot(float t){t=Clamp01(t)-1;return 1+2.70158f*t*t*t+1.70158f*t*t;}
    float ChoicePop(int k)=>Overshoot((menuAge-k*.07f)/.32f);
    // Screen spot of choice k's pedestal: an arc round the lord, the outer two beside her and the
    // inner two over her head, kept inside the screen as a group.
    V ChoiceSpot(int k){
        int site=game.Near();V c=Pixel(game.towers[Max(0,site)].p);
        if(game.Kinds<4)return new V(Clamp(c.x,90+80*(game.Kinds-1),630-80*(game.Kinds-1))+(k-(game.Kinds-1)*.5f)*160,Max(top+ChoiceHeight+190,c.y-115*zoom));
        float spread=95*zoom,shift=0;
        float left=c.x-1.5f*spread,right=c.x+1.5f*spread;
        if(left<80)shift=80-left;else if(right>640)shift=640-right;
        return new V(c.x+(k-1.5f)*spread+shift,c.y-(k==1||k==2?160:40)*zoom);
    }
    float ChoiceHeight=>100*zoom;
    Rect ChoiceRect(int k){V s=ChoiceSpot(k);float h=ChoiceHeight;return new Rect(s.x-72,s.y-h-24,144,h+70);}
    void Choices(){
        if(!Menu){menuAge=0;return;}
        menuAge+=Min(Time.unscaledDeltaTime,.08f);
        float t=Time.unscaledTime;
        for(int k=0;k<game.Kinds;k++){
            float pop=ChoicePop(k);if(pop<=.01f)continue;
            V s=ChoiceSpot(k);float d=Depth(s.y)-.6f;bool can=game.ore>=Siege.Price[k];
            float size=.95f*zoom*pop;
            // Contact shadow, then the pedestal as real geometry, turning slowly.
            tint.SetColor("_Tint",new Color(.06f,.04f,.02f,.45f*Clamp01(pop)));
            Sprite(quad,shade,s+new V(8,4)*zoom,96*zoom*pop,34*zoom*pop,d+.1f,0,tint);
            Graphics.DrawMesh(pedestal,Matrix4x4.TRS(GroundAt(s)-cam.transform.forward*.6f,Quaternion.Euler(0,t*40+k*90,0),Vector3.one*size),solid,0,cam);
            // The tower stands on the drum and breathes; towers the gold cannot pay for are dimmed.
            Rect cell=cells[building[k]];
            float breathe=1+.03f*Sin(t*2.4f+k);
            float h=ChoiceHeight*pop*breathe,w=h*cell.width/cell.height;
            float lift=.2f*size*42.43f;
            tint.SetColor("_Tint",can?Color.white:new Color(.55f,.55f,.62f,1));
            Sprite(tiles[building[k]],ink,s-V.up*(lift+h*.485f-h*.03f),w,h,d-.05f,0,tint);
        }
    }
    // Build plots: every site the gold can pay for, plus the one the hero stands on (4 is the gate).
    bool Plot(int i,int near){
        bool done=i==4?game.Intro||game.gate>=game.Hp:game.towers[i].level>=game.Cap;
        return !done&&(game.CanBuy(i)||near==i);
    }
    // The castle repair plot sits beside the castle, out of the way of the attackers in front.
    V Repair=>game.Gate+new V(1.55f,.62f);
    V PlotAt(int i)=>i==4?Pixel(Repair):Pixel(game.towers[i].p)+new V(0,game.towers[i].level==0?0:46*zoom);
    V PlotSize=>new V(128*zoom,96*zoom);
    void Plots(int near){
        V size=PlotSize;
        for(int i=0;i<=4;i++){
            if(!Plot(i,near))continue;
            V c=PlotAt(i);float d=Depth(c.y)+.9f;bool can=game.CanBuy(i);
            tint.SetColor("_Tint",near==i?new Color(.1f,.36f,1,.86f):new Color(.06f,.17f,.1f,.55f));
            Sprite(quad,plotMat,c,size.x,size.y,d,0,tint);
            float k=near==i&&can?Clamp01(game.build/Siege.BuildTime):0;
            if(k>0){
                tint.SetColor("_Tint",new Color(.55f,.92f,.38f,.9f));
                Sprite(quad,plain,new V(c.x-size.x*.4f*(1-k),c.y),size.x*.8f*k,size.y*.2f,d-.01f,0,tint);
            }

        }
    }
    readonly int[] accents={0xFFE256,0xFF5821,0x57E8FF,0xFFB12C,0xFFF0B4,0xFF5821,0xC6FF48,0xFFE276};
    struct Fx {public V a,b;public float life;public int k;public bool burst;}
    Fx[] effects=new Fx[140];int fx;
    struct Arrow {public V a,b;public float t,time,lift;}
    Arrow[] arrows=new Arrow[96];int shots;
    void Effect(V a,V b,int k,bool burst=false){
        // The hero (6) and the arrow tower (0) loose real arrows.
        if(!burst&&(k==6||k==0)){
            float d=V.Distance(a,b);
            arrows[shots++%arrows.Length]=new Arrow{a=a,b=b,time=.12f+d*.05f,lift=k==6?1.16f*ArcherScale(a):2.05f};
            return;
        }
        effects[fx++%effects.Length]=new Fx{a=a,b=b,k=k,life=.31f,burst=burst};
        if(!burst&&k==1&&Active)Play(3);
    }
    void Arrows(float dt){
        for(int i=0;i<arrows.Length;i++){
            ref var r=ref arrows[i];if(r.time<=0)continue;
            r.t+=dt;float u=r.t/r.time;
            if(u>=1){r.time=0;LightAt(Pixel(r.b,.55f),30*zoom,0xFFF2B0);continue;}
            Vector3 a=Floor(r.a)+Vector3.up*r.lift*zoom,b=Floor(r.b)+Vector3.up*.55f*zoom;
            float arc=(b-a).magnitude*.16f;
            Vector3 pos=Vector3.Lerp(a,b,u)+Vector3.up*Sin(PI*u)*arc;
            Vector3 dir=(b-a)+Vector3.up*Cos(PI*u)*PI*arc;
            var pose=Matrix4x4.TRS(pos-cam.transform.forward*16,Quaternion.LookRotation(dir),Vector3.one*.85f*zoom);
            Graphics.DrawMesh(shaft,pose,wood,0,cam);
            Graphics.DrawMesh(head,pose,steel,0,cam);
            Graphics.DrawMesh(fletch,pose,feather,0,cam);
        }
    }
    float TowerHeight(Siege.Post t)=>(t.kind==0?139:t.kind==3?148:t.kind==2?144:142)+6*t.level;
    void Paint(float dt){
        paper.mainTexture=grounds[game.map];
        Sprite(quad,paper,OnScreen(new V(ArtW/2,ArtH/2)),ArtW*view,ArtH*view,30);
        float time=game.clock,z=zoom;
        if(game.map==0){
            // Enemy gate where the road leaves the painting on the left: a dark swirl with a
            // pulsing red glow; the troops march out of it.
            V gate=Pixel(Siege.Art(30,1191));float beat=.5f+.5f*Sin(time*4);
            tint.SetColor("_Tint",new Color(.16f,.03f,.08f,.75f));
            Sprite(quad,shade,gate,120*z,62*z,Depth(gate.y)+1.2f,0,tint);
            tint.SetColor("_Tint",new Color(.45f,.05f,.12f,.8f));
            Sprite(quad,shade,gate,72*z,36*z,Depth(gate.y)+1.19f,0,tint);
            LightAt(gate-V.up*14*z,(110+24*beat)*z,0xFF3B3B,.6f);
            for(int j=0;j<5;j++){
                float a=time*2.2f+j*2*PI/5;
                LightAt(gate+new V(Cos(a)*46,Sin(a)*22-10)*z,14*z,0xFF8A5A);
            }
            // Advance the markers in field distance, so they turn with the road.
            for(float d=time%1.18f;d<game.Length(2)-.3f;d+=1.18f){
                V a=Pixel(game.Along(2,d)),dir=Pixel(game.Along(2,d+.25f))-a;
                Sprite(quad,route,a,15*z,16*z,27,-Atan2(dir.y,dir.x)*Rad2Deg);
            }
        }
        Mines(time);
        Castle(time);
        int near=game.Near();
        for(int i=0;i<4;i++){
            var t=game.towers[i];
            if(t.level==0)continue;
            if(near==i)Sprite(quad,foot,Pixel(t.p),126*z,45*z,Depth(Pixel(t.p).y)-.24f);
            // The art stops a little above the card's bottom edge, so drop the card onto the ground,
            // and pin it there with a footprint shadow under all the stand's legs.
            float tall=TowerHeight(t);
            Footprint(t.p,tall*z*cells[building[t.kind]].width/cells[building[t.kind]].height,tall*z);
            Unit(building[t.kind],t.p,tall,-tall*.03f,0,null,false,false);
        }
        Plots(near);
        Choices();
        foreach(var e in game.enemies){
            float size=EnemySize(e);
            float a=time*(e.type==1?14:9)+e.offset*60;
            if(e.fire>0)LightAt(Pixel(e.p,.23f),54*z,0xFF5B0E);
            // At the castle they hack at it: a quick lunge and swing.
            float roll=e.attack>0?Sin(time*12+e.offset*40)*16:Sin(a)*4;
            var feet=Pixel(e.p);
            float diameter=size*z*.94f;
            Sprite(quad,enemyRing,feet,diameter,diameter*.64f,Depth(feet.y)+.08f);
            bool left=game.Along(e.lane,e.dist+.4f).x<game.Along(e.lane,e.dist-.4f).x;
            Unit(4+e.type,e.p,size,Abs(Sin(a))*4,roll,e.hit>0?flash:e.slow>0?chill:ink,left);
        }
        Coins();
        var lord=game.lord;
        float range=Siege.Range*UnitX*view;
        Sprite(quad,rangeRing,Pixel(lord),2*range,2*Siege.Range*UnitZ*view,26);
        // The ring under the lord takes the family colour chosen at creation.
        tint.SetColor("_Tint",Hue(Profile.Crests[profile.crest]));
        float ringSize=ArcherScale(lord)*z;
        Sprite(quad,foot,Pixel(lord),62*ringSize,41*ringSize,Depth(Pixel(lord).y)+.05f,0,tint);
        Archer(dt);
        Arrows(dt);
        for(int i=0;i<effects.Length;i++){
            ref var f=ref effects[i];if(f.life<=0)continue;
            f.life-=dt;float t=1-Clamp01(f.life/.31f);
            int color=accents[f.k];
            if(f.burst){
                for(int j=0;j<7;j++){
                    float a=j*2*PI/7;
                    LightAt(Pixel(f.a,.52f)+new V(Cos(a),Sin(a))*t*44*z,28*(1-t)*z,color);
                }
            }else {
                var start=Floor(f.a)+Vector3.up*(f.k<4?2.05f:1.12f)*z;
                var end=Floor(f.b)+Vector3.up*.59f*z;
                for(int j=0;j<6;j++){
                    float u=Max(0,t-j*.034f);
                    Vector3 pos=Vector3.Lerp(start,end,u)+Vector3.up*(Sin(u*PI)*(f.k==1?1.85f:.42f))*z;
                    if(j==0&&f.k==1)Graphics.DrawMesh(orb,Matrix4x4.TRS(pos-cam.transform.forward*16,Quaternion.identity,Vector3.one*.42f*z),brass,0,cam);
                    var screen=cam.WorldToScreenPoint(pos);
                    LightAt(new V(screen.x/scale,H-screen.y/scale),(j==0?37:23-j*3)*z,j==0?0xFFFFBF:color);
                }
            }
        }
    }
}
