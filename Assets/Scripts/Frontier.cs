using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

// Battlefield renderer: the painted valley (Valley.png) is the ground layer and every unit,
// tower and effect is a camera-facing card or lit mesh placed in the same 3D scene.
public partial class Frontier:MonoBehaviour {
    Camera cam;
    Siege game;
    Texture2D royal,atlas,ui;
    Texture2D[] grounds;
    Shader cutout;
    Material paper,ink,shade,ring,foot,glow,chill,flash;
    Mesh quad,orb,gem,shaft,head,fletch;
    Material crystal,brass,wood,steel,feather,plot,plain;
    Mesh[] tiles=new Mesh[16];
    readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
    static Color32 Hue(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    // Sprite cells in Atlas.png (1254 x 1254), measured from the alpha channel with a small margin.
    static readonly Rect[] cells={
        new Rect(13,28,302,271),new Rect(329,35,286,264),new Rect(633,34,295,264),new Rect(971,7,267,297),
        new Rect(10,315,308,293),new Rect(331,329,291,280),new Rect(636,336,299,275),new Rect(963,369,274,211),
        new Rect(27,644,254,262),new Rect(375,621,224,295),new Rect(606,661,295,231),new Rect(930,633,318,277),
        new Rect(47,929,223,307),new Rect(375,920,196,328),new Rect(654,943,236,295),new Rect(969,931,256,307)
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
        cam=gameObject.AddComponent<Camera>();cam.orthographic=true;
        cam.transparencySortMode=TransparencySortMode.Orthographic;
        cam.transform.rotation=Quaternion.Euler(45,0,0);
        cam.transform.position=-cam.transform.forward*60;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Hue(0x0A1A36);
        gameObject.AddComponent<AudioListener>();
        royal=Resources.Load<Texture2D>("Royal");atlas=Resources.Load<Texture2D>("Atlas");ui=Resources.Load<Texture2D>("Ui");
        cutout=Resources.Load<Shader>("Cutout");
        quad=Quad();orb=Ball();
        grounds=new[]{Resources.Load<Texture2D>("Valley"),Resources.Load<Texture2D>("Maple")};
        paper=Sheet(grounds[0]);ink=Sheet(atlas);
        shade=Sheet(null,1,0x291909,.54f);ring=Sheet(null,2,0x54EBFF);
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
        // Dashed outline for the build plots, drawn flat on the ground under the units.
        var dashes=new Texture2D(240,120,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
        var px=new Color32[240*120];
        for(int y=0;y<120;y++)for(int x=0;x<240;x++){
            bool edgeX=y<6||y>=114,edgeY=x<6||x>=234;
            bool on=edgeX&&(x/15)%2==0||edgeY&&(y/15)%2==0;
            px[y*240+x]=on?new Color32(255,255,255,255):new Color32(255,255,255,0);
        }
        dashes.SetPixels32(px);dashes.Apply();
        plot=Sheet(dashes);plain=Sheet(Texture2D.whiteTexture);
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
    // Keeps the hero a little below the middle of the screen, so more of the road ahead shows.
    void Follow(float dt,bool snap=false){
        V hero=Art(game.lord);
        float x=Clamp(360-hero.x*view,720-ArtW*view,0),y=Clamp(H*.6f-hero.y*view,H-ArtH*view,0);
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
        if(shadow)Sprite(quad,shade,s+new V(2,-2),w*.9f,height*.22f,Depth(s.y)+.035f);
        Sprite(tiles[tile],mat??ink,s-V.up*(height*.485f+lift),(flip?-w:w)*turn,height,Depth(s.y)-layer,roll);
    }
    readonly int[] building={13,14,15,12};
    // Build plots: every site the ore can pay for, plus the one the hero stands on (4 is the gate).
    bool Plot(int i,int near){
        bool done=i==4?game.gate>=game.Hp:game.towers[i].level==5;
        return !done&&(game.CanBuy(i)||near==i);
    }
    V PlotAt(int i)=>i==4?Pixel(new V(0,-6.9f)):Pixel(game.towers[i].p)+new V(0,game.towers[i].level==0?0:26*zoom);
    V PlotSize=>new V(100*zoom,48*zoom);
    void Plots(int near){
        V size=PlotSize;
        for(int i=0;i<=4;i++){
            if(!Plot(i,near))continue;
            V c=PlotAt(i);float d=Depth(c.y)+.9f;bool can=game.CanBuy(i);
            tint.SetColor("_Tint",new Color(.02f,.07f,.15f,.38f));Sprite(quad,plain,c,size.x,size.y,d,0,tint);
            float k=near==i&&can?Clamp01(game.build/Siege.BuildTime):0;
            if(k>0){
                tint.SetColor("_Tint",new Color(.24f,.77f,.29f,.75f));
                Sprite(quad,plain,new V(c.x-size.x*(1-k)/2,c.y),size.x*k,size.y,d-.01f,0,tint);
            }
            float pulse=near==i?1:.7f+.3f*Sin(Time.unscaledTime*5);
            tint.SetColor("_Tint",can?new Color(1,1,1,pulse):new Color(1,.6f,.54f,.9f));
            Sprite(quad,plot,c,size.x,size.y,d-.02f,0,tint);
        }
    }
    const int ArcherTile=5;
    float turn=-1;
    readonly int[] accents={0xFFE256,0xFF5821,0x57E8FF,0xFFB12C,0xFFF0B4,0xFF5821,0xC6FF48,0xFFE276};
    struct Fx {public V a,b;public float life;public int k;public bool burst;}
    Fx[] effects=new Fx[140];int fx;
    struct Arrow {public V a,b;public float t,time,lift;}
    Arrow[] arrows=new Arrow[96];int shots;
    void Effect(V a,V b,int k,bool burst=false){
        // The hero (6) and the arrow tower (0) loose real arrows.
        if(!burst&&(k==6||k==0)){
            float d=V.Distance(a,b);
            arrows[shots++%arrows.Length]=new Arrow{a=a,b=b,time=.12f+d*.05f,lift=k==6?1.05f:2.05f};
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
    float TowerHeight(int i)=>((i==0)?178:i==3?150:i==2?140:130)+6*game.towers[i].level;
    void Paint(float dt){
        paper.mainTexture=grounds[game.map];
        Sprite(quad,paper,OnScreen(new V(ArtW/2,ArtH/2)),ArtW*view,ArtH*view,30);
        float time=game.clock,z=zoom;
        for(int i=1;i<3;i++){
            var p=game.mines[i];Unit(7,p,52);
            var pos=Floor(p)+Vector3.up*(1.37f+.09f*Sin(time*3+i))*z-cam.transform.forward*1.6f;
            Graphics.DrawMesh(gem,Matrix4x4.TRS(pos,Quaternion.Euler(0,time*91,15),Vector3.one*.37f*z),crystal,0,cam);
            LightAt(Pixel(p,1.14f),35*z,0x74FFFF);
        }
        int near=game.Near();
        for(int i=0;i<4;i++){
            var t=game.towers[i];
            if(t.level==0)continue;
            if(near==i)Sprite(quad,foot,Pixel(t.p),126*z,45*z,Depth(Pixel(t.p).y)-.24f);
            Unit(building[i],t.p,TowerHeight(i));
        }
        Plots(near);
        foreach(var e in game.enemies){
            float size=EnemySize(e);
            float a=time*(e.type==1?14:9)+e.offset*60;
            if(e.fire>0)LightAt(Pixel(e.p,.23f),54*z,0xFF5B0E);
            Unit(8+e.type,e.p,size,Abs(Sin(a))*4,Sin(a)*4,e.hit>0?flash:e.slow>0?chill:ink);
        }
        // The archer: the card sweeps round when she changes direction, bobs and leans into a run
        // and kicks back for a moment after each shot. The atlas art faces left.
        var lord=game.lord;float run=Clamp01(motion.magnitude),step=Sin(time*13);
        turn=MoveTowards(turn,game.face,dt*7);
        float kick=game.draw<.16f?(1-game.draw/.16f):0;
        Sprite(quad,ring,Pixel(lord),96*z,33*z,Depth(Pixel(lord).y)-.04f);
        Unit(ArcherTile,lord,108,Abs(step)*run*7+1.2f*Sin(time*3),-game.face*(run*7+step*run*3)+game.face*kick*6,
            null,false,true,.12f,-turn*(1-.06f*kick));
        if(game.mine>=0){
            var hit=Pixel(game.mines[game.mine],.6f);
            LightAt(hit,(46+24*Sin(time*7))*z,0xFFFFAE);
            for(int i=0;i<6;i++){
                float u=Repeat(time*1.6f+i/6f,1);
                LightAt(hit+new V((i-3)*u*12,-Sin(PI*u)*37)*z,12*z,0xFFEB5A);
            }
        }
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
