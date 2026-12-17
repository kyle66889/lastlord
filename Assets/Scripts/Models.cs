using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Low-poly 3D models built in code with flat-shaded vertex colours (Facets shader): the archer
// hero (separate parts, animated), the castle, and the ore chunks that roll out of mines and
// fallen enemies.
public partial class Frontier {
    // Collects flat-shaded triangles; every face gets its own vertices so normals stay hard.
    class Kit {
        readonly List<Vector3> v=new List<Vector3>();readonly List<Color32> c=new List<Color32>();readonly List<int> t=new List<int>();
        public void Tri(Vector3 a,Vector3 b,Vector3 d,int col){
            int i=v.Count;v.Add(a);v.Add(b);v.Add(d);
            var k=Hue(col);c.Add(k);c.Add(k);c.Add(k);t.Add(i);t.Add(i+1);t.Add(i+2);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,int col){Tri(a,b,d,col);Tri(a,d,e,col);}
        public void Box(Vector3 center,Vector3 size,int col,Quaternion? turn=null){
            var q=turn??Quaternion.identity;Vector3 h=size/2;
            Vector3 P(float x,float y,float z)=>center+q*new Vector3(x*h.x,y*h.y,z*h.z);
            Quad(P(-1,-1,-1),P(-1,1,-1),P(1,1,-1),P(1,-1,-1),col);
            Quad(P(1,-1,1),P(1,1,1),P(-1,1,1),P(-1,-1,1),col);
            Quad(P(-1,-1,1),P(-1,1,1),P(-1,1,-1),P(-1,-1,-1),col);
            Quad(P(1,-1,-1),P(1,1,-1),P(1,1,1),P(1,-1,1),col);
            Quad(P(-1,1,-1),P(-1,1,1),P(1,1,1),P(1,1,-1),col);
            Quad(P(-1,-1,1),P(-1,-1,-1),P(1,-1,-1),P(1,-1,1),col);
        }
        // Upright prism (a low-poly cylinder) standing on its base centre.
        public void Prism(Vector3 b,float r,float h,int sides,int col,int cap=-1){
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                var p0=b+new Vector3(Cos(a0)*r,0,Sin(a0)*r);var p1=b+new Vector3(Cos(a1)*r,0,Sin(a1)*r);
                Quad(p0,p0+Vector3.up*h,p1+Vector3.up*h,p1,col);
                Tri(b+Vector3.up*h,p1+Vector3.up*h,p0+Vector3.up*h,cap<0?col:cap);
            }
        }
        public void Cone(Vector3 b,float r,float h,int sides,int col){
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                Tri(b+new Vector3(Cos(a0)*r,0,Sin(a0)*r),b+Vector3.up*h,b+new Vector3(Cos(a1)*r,0,Sin(a1)*r),col);
            }
        }
        public void Ball(Vector3 center,Vector3 radius,int col,int rings=5,int sides=8,float rough=0,System.Random rng=null){
            Vector3 S(int r,int s){
                if(r==0)return center+Vector3.up*radius.y;if(r==rings)return center+Vector3.down*radius.y;
                float a=PI*r/rings,b=2*PI*s/sides;float j=rough>0?1+rough*((float)rng.NextDouble()-.5f):1;
                return center+Vector3.Scale(new Vector3(Sin(a)*Cos(b),Cos(a),Sin(a)*Sin(b)),radius)*j;
            }
            var grid=new Vector3[rings+1,sides+1];
            for(int r=0;r<=rings;r++)for(int s=0;s<=sides;s++)grid[r,s]=s==sides?grid[r,0]:S(r,s);
            for(int r=0;r<rings;r++)for(int s=0;s<sides;s++)
                Quad(grid[r,s],grid[r,s+1],grid[r+1,s+1],grid[r+1,s],col);
        }
        public Mesh Bake(){
            var m=new Mesh();m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
    Mesh torso,skull,cape,leg,sleeve,hand,bow,rope,rock,castle;
    Material solid;
    // Model scale: about 80 px tall on screen, a bit taller than a goblin next to her (about 65 px) and well under a tower.
    const float Hero=1.14f;
    float yaw=180,stride;
    // Archer palette, after her illustration.
    const int Tunic=0x2F7D3B,Hood=0x3E9440,Cloak=0x2A6431,Skin=0xF3C49C,Hair=0xF2D06B,Pants=0x4A4030,BootLeather=0x6E4426,Leather=0x8A5428,GoldTrim=0xE8B53A;
    void BuildModels(){
        solid=new Material(crystal);solid.SetColor("_Tint",Color.white);solid.renderQueue=3000;
        var k=new Kit();
        // Torso, pivot at the hips.
        k.Ball(new Vector3(0,.21f,0),new Vector3(.165f,.226f,.134f),Tunic);
        k.Cone(new Vector3(0,-.03f,0),.2f,.38f,10,0x247348);
        k.Prism(new Vector3(0,.065f,0),.164f,.056f,10,Leather);
        k.Box(new Vector3(0,.1f,.16f),new Vector3(.07f,.055f,.02f),GoldTrim);
        k.Ball(new Vector3(0,.36f,0),new Vector3(.224f,.082f,.158f),Hood);
        k.Box(new Vector3(0,.232f,.13f),new Vector3(.046f,.33f,.032f),Leather,Quaternion.Euler(0,0,38));
        k.Ball(new Vector3(0,.35f,.16f),Vector3.one*.05f,GoldTrim);
        for(int s=-1;s<=1;s+=2){
            k.Ball(new Vector3(s*.18f,.328f,0),new Vector3(.086f,.064f,.112f),GoldTrim);
            k.Ball(new Vector3(s*.18f,.35f,0),new Vector3(.084f,.064f,.11f),0x36725B);
        }
        k.Box(new Vector3(.07f,.26f,-.15f),new Vector3(.1f,.32f,.1f),Leather,Quaternion.Euler(0,0,-22));
        for(int i=0;i<3;i++)k.Box(new Vector3(.12f+i*.03f,.46f+i*.01f,-.15f),new Vector3(.03f,.1f,.03f),0xE5463A,Quaternion.Euler(0,0,-22));
        torso=k.Bake();
        k=new Kit();
        // Head, pivot at the neck: face, eyes, elf ears, hair and hood.
        k.Ball(new Vector3(0,.14f,0),new Vector3(.13f,.14f,.13f),Skin);
        k.Box(new Vector3(-.05f,.15f,.12f),new Vector3(.035f,.05f,.02f),0x1C6E66);
        k.Box(new Vector3(.05f,.15f,.12f),new Vector3(.035f,.05f,.02f),0x1C6E66);
        k.Tri(new Vector3(-.12f,.12f,.02f),new Vector3(-.26f,.22f,-.02f),new Vector3(-.12f,.18f,-.03f),Skin);
        k.Tri(new Vector3(-.12f,.12f,.02f),new Vector3(-.12f,.18f,-.03f),new Vector3(-.26f,.22f,-.02f),Skin);
        k.Tri(new Vector3(.12f,.12f,.02f),new Vector3(.12f,.18f,-.03f),new Vector3(.26f,.22f,-.02f),Skin);
        k.Tri(new Vector3(.12f,.12f,.02f),new Vector3(.26f,.22f,-.02f),new Vector3(.12f,.18f,-.03f),Skin);
        k.Ball(new Vector3(0,.17f,-.03f),new Vector3(.145f,.14f,.14f),Hair);
        k.Box(new Vector3(0,-.02f,-.1f),new Vector3(.24f,.3f,.07f),Hair);
        k.Ball(new Vector3(0,.22f,-.045f),new Vector3(.16f,.13f,.15f),Hood);
        // Gold-edged hood, temple curls and a swept red feather.
        k.Prism(new Vector3(0,.222f,-.045f),.162f,.026f,12,GoldTrim);
        k.Ball(new Vector3(0,.25f,.11f),new Vector3(.035f,.045f,.026f),0x26EACA);
        for(int side=-1;side<=1;side+=2){
            k.Ball(new Vector3(side*.122f,.095f,.065f),new Vector3(.036f,.13f,.048f),Hair);
            k.Ball(new Vector3(side*.05f,.164f,.134f),Vector3.one*.011f,0xFFFFFF,3,5);
        }
        for(int i=0;i<5;i++)
            k.Ball(new Vector3(.09f+.024f*i,.29f+.028f*i,-.06f-.029f*i),
                new Vector3(.035f,.05f,.035f)*(1-i*.1f),i<3?0xD33824:0xFF822E,3,6);
        skull=k.Bake();
        k=new Kit();
        k.Box(new Vector3(0,-.26f,0),new Vector3(.36f,.52f,.035f),Cloak);
        k.Box(new Vector3(0,-.49f,-.02f),new Vector3(.36f,.024f,.014f),GoldTrim);
        for(int side=-1;side<=1;side+=2)
            k.Box(new Vector3(side*.057f,-.27f,-.022f),new Vector3(.028f,.19f,.013f),GoldTrim,Quaternion.Euler(0,0,-side*38));
        k.Box(new Vector3(0,-.01f,.0f),new Vector3(.38f,.05f,.05f),GoldTrim);
        cape=k.Bake();
        k=new Kit();
        // Leg, pivot at the hip joint.
        k.Box(new Vector3(0,-.15f,0),new Vector3(.11f,.3f,.12f),Pants);
        k.Box(new Vector3(0,-.38f,.025f),new Vector3(.13f,.2f,.17f),BootLeather);
        k.Box(new Vector3(0,-.28f,.025f),new Vector3(.14f,.04f,.18f),GoldTrim);
        leg=k.Bake();
        k=new Kit();
        k.Box(new Vector3(0,0,.5f),new Vector3(.085f,.085f,1),Tunic);
        k.Box(new Vector3(0,0,.74f),new Vector3(.1f,.1f,.34f),Leather);
        k.Box(new Vector3(0,0,.89f),new Vector3(.105f,.105f,.07f),GoldTrim);
        sleeve=k.Bake();
        k=new Kit();
        k.Box(Vector3.zero,new Vector3(.07f,.07f,.07f),Skin);
        hand=k.Bake();
        k=new Kit();
        // Bow: grip at the origin, limbs curving back to tips at (0,±.42,-.2).
        for(int i=-5;i<5;i++){
            float a0=i/5f*1.1f,a1=(i+1)/5f*1.1f;
            var p0=new Vector3(0,Sin(a0)*.46f,(Cos(a0)-1)*.46f*.95f);var p1=new Vector3(0,Sin(a1)*.46f,(Cos(a1)-1)*.46f*.95f);
            k.Box((p0+p1)/2,new Vector3(.04f,(p1-p0).magnitude+.01f,.05f),GoldTrim,Quaternion.FromToRotation(Vector3.up,p1-p0));
        }
        k.Box(Vector3.zero,new Vector3(.055f,.1f,.065f),Leather);
        bow=k.Bake();
        k=new Kit();
        k.Box(new Vector3(0,0,.5f),new Vector3(.012f,.012f,1),0xFFF6DB);
        rope=k.Bake();
        k=new Kit();
        var rng=new System.Random(3);
        k.Ball(Vector3.zero,new Vector3(.5f,.4f,.46f),0xB9C2CF,3,6,.35f,rng);
        k.Ball(new Vector3(.18f,.18f,.1f),new Vector3(.16f,.2f,.14f),0x8FE3FF,2,4);
        rock=k.Bake();
        castle=Castle();
    }
    static Mesh Castle(){
        var k=new Kit();
        const int Stone=0xCFC6B6,Light=0xDDD5C6,Dark=0x9A9182,Roof=0x2F5FB8,Wood=0x6B4423;
        // Stepped masonry and individual paving stones around the courtyard.
        k.Box(new Vector3(0,.065f,0),new Vector3(2.36f,.13f,1.96f),0x645D62);
        for(int x=-3;x<=3;x++)for(int z=-3;z<=3;z++)
            k.Box(new Vector3(x*.32f,.14f,z*.27f),new Vector3(.309f,.04f,.259f),
                (x+z)%2==0?0xAFA092:0x988879);
        k.Box(new Vector3(0,.6f,0),new Vector3(1.8f,.95f,1.45f),Stone);
        k.Box(new Vector3(0,1.028f,0),new Vector3(1.9f,.06f,1.52f),Dark);
        k.Box(new Vector3(0,1.074f,0),new Vector3(1.93f,.038f,1.56f),Light);
        k.Box(new Vector3(0,.23f,0),new Vector3(1.85f,.14f,1.48f),Dark);
        for(int i=0;i<7;i++){
            float x=-.78f+i*.26f;
            k.Box(new Vector3(x,1.15f,-.69f),new Vector3(.15f,.15f,.12f),Light);
            k.Box(new Vector3(x,1.15f,.69f),new Vector3(.15f,.15f,.12f),Light);
        }
        for(int i=0;i<5;i++){
            float z=-.52f+i*.26f;
            k.Box(new Vector3(-.87f,1.15f,z),new Vector3(.12f,.15f,.15f),Light);
            k.Box(new Vector3(.87f,1.15f,z),new Vector3(.12f,.15f,.15f),Light);
        }
        // Gate and banners on the front (camera side, -z).
        k.Box(new Vector3(0,.42f,-.74f),new Vector3(.62f,.66f,.04f),GoldTrim);
        k.Box(new Vector3(0,.4f,-.76f),new Vector3(.52f,.58f,.04f),Wood);
        k.Box(new Vector3(0,.4f,-.785f),new Vector3(.04f,.58f,.02f),0x4A2E17);
        for(int i=0;i<3;i++){
            k.Box(new Vector3(0,.16f-i*.05f,-.86f-i*.128f),new Vector3(.68f+i*.08f,.07f,.14f),Light);
            k.Box(new Vector3(0,.26f+i*.18f,-.8f),new Vector3(.51f,.031f,.025f),0x392934);
        }
        // Tiered blue shingles with navy eaves, brass flashing and finials.
        void Spire(Vector3 basePoint,float radius,float height){
            k.Prism(basePoint-Vector3.up*.12f,radius*.94f,.09f,8,0x233457);
            k.Prism(basePoint-Vector3.up*.035f,radius,.045f,8,GoldTrim);
            for(int tier=0;tier<3;tier++){
                float f=tier*.27f;
                var at=basePoint+Vector3.up*(height*f);
                float r=radius*(1-f);
                k.Prism(at,r,.035f,8,0x15366F);
                k.Cone(at+Vector3.up*.035f,r,height*(1-f)*.86f,8,
                    tier==0?Roof:tier==1?0x3279DA:0x4B9FF5);
            }
            k.Ball(basePoint+Vector3.up*height,Vector3.one*.052f,GoldTrim,3,8);
        }
        for(int s=-1;s<=1;s+=2){
            k.Box(new Vector3(s*.5f,.68f,-.75f),new Vector3(.24f,.46f,.03f),0x2B4FA8);
            k.Box(new Vector3(s*.5f,.7f,-.77f),new Vector3(.1f,.12f,.02f),GoldTrim);
        }
        // Windows follow the octagonal faces, including the angled returns.
        void Windows(Vector3 b,float radius,float y){
            for(int i=4;i<8;i++){
                float angle=(i+.5f)*45;
                var rotation=Quaternion.Euler(0,-angle,0);
                var center=b+Vector3.up*y+rotation*Vector3.right*(radius*.924f);
                void Block(float x,float h,float w,float height,int color)=>
                    k.Box(center+rotation*new Vector3(x,h,0),new Vector3(.028f,height,w),color,rotation);
                Block(0,0,.133f,.267f,0x867265);
                Block(.009f,0,.093f,.224f,0x32273B);
                Block(.016f,.01f,.047f,.15f,0xFFBA44);
                Block(.022f,-.13f,.18f,.04f,Light);
            }
        }
        // Four corner towers with blue roofs and pennants.
        for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
            var b=new Vector3(sx*.9f,.14f,sz*.72f);
            k.Prism(b,.32f,1.28f,8,Dark);
            for(int row=0;row<5;row++)
                k.Prism(b+Vector3.up*(.22f+row*.18f),.33f,.167f,8,row%2==0?Stone:Light);
            Windows(b,.33f,.77f);
            k.Prism(b,.38f,.17f,8,Dark);
            k.Prism(b+Vector3.up*.17f,.36f,.06f,8,Stone);
            k.Prism(b+Vector3.up*1.12f,.355f,.07f,8,Dark);
            k.Prism(b+Vector3.up*1.19f,.37f,.09f,8,Light);
            for(int i=0;i<8;i++){
                float a=2*PI*(i+.5f)/8;
                k.Box(b+new Vector3(Cos(a)*.31f,1.36f,Sin(a)*.31f),new Vector3(.11f,.14f,.11f),Stone,Quaternion.Euler(0,-a*Rad2Deg,0));
            }
            Spire(b+Vector3.up*1.43f,.42f,.62f);
            k.Box(b+Vector3.up*2.1f,new Vector3(.03f,.22f,.03f),GoldTrim);
            k.Box(b+new Vector3(.1f,2.15f,0),new Vector3(.18f,.1f,.02f),0xD8443A);
        }
        // Central keep.
        var c=new Vector3(0,.14f,.22f);
        k.Prism(c,.46f,1.85f,8,Stone);
        Spire(c+Vector3.up*1.85f,.58f,.8f);
        k.Box(c+Vector3.up*2.7f,new Vector3(.04f,.3f,.04f),GoldTrim);
        k.Box(c+new Vector3(.14f,2.78f,0),new Vector3(.26f,.15f,.02f),0x2B4FA8);
        Windows(c,.46f,1.49f);
        k.Prism(c+Vector3.up*1.27f,.49f,.06f,8,Light);
        // Bake cool foundation shade and warm sun into the mesh once.
        var mesh=k.Bake();
        var colors=mesh.colors32;
        var vertices=mesh.vertices;
        for(int i=0;i<vertices.Length;i++){
            var p=vertices[i];
            float light=Clamp01(.15f+p.y*.53f-p.x*.13f);
            colors[i]=(Color)colors[i]*Color.Lerp(new Color(.58f,.56f,.64f),new Color(1.08f,1.02f,.97f),light);
        }
        mesh.colors32=colors;
        return mesh;
    }
    // World-space vector of a field direction at the hero's spot (field x and depth are scaled
    // differently on the painting).
    Vector3 Heading(V at,V dir)=>Floor(at+dir.normalized*.5f)-Floor(at);
    void Archer(float dt){
        var p=game.lord;float run=Clamp01(motion.magnitude);
        bool aiming=game.draw<1.1f&&game.aim.sqrMagnitude>.01f;
        Vector3 look=aiming?Heading(p,game.aim):run>.1f?Heading(p,new V(motion.x,motion.y)):Vector3.zero;
        if(look.sqrMagnitude>1e-5f)yaw=MoveTowardsAngle(yaw,Atan2(look.x,look.z)*Rad2Deg,dt*720);
        stride+=dt*run*11;
        float swing=Sin(stride)*38*run,bob=Abs(Sin(stride))*.035f*run+.008f*Sin(game.clock*3);
        float S=Hero*zoom;
        var root=Matrix4x4.TRS(Floor(p)+Vector3.up*bob*S,Quaternion.Euler(0,yaw,0),Vector3.one*S);
        Matrix4x4 At(Vector3 pos,Quaternion rot)=>root*Matrix4x4.TRS(pos,rot,Vector3.one);
        void Draw(Mesh m,Matrix4x4 pose)=>Graphics.DrawMesh(m,pose,solid,0,cam);
        Draw(leg,At(new Vector3(-.085f,.5f,0),Quaternion.Euler(swing,0,0)));
        Draw(leg,At(new Vector3(.085f,.5f,0),Quaternion.Euler(-swing,0,0)));
        var lean=Quaternion.Euler(8*run+(aiming?4:0),0,0);
        var body=At(new Vector3(0,.5f,0),lean);
        Draw(torso,body);
        Draw(skull,body*Matrix4x4.TRS(new Vector3(0,.4f,0),Quaternion.Euler(-12,0,0),Vector3.one*1.25f));
        Draw(cape,body*Matrix4x4.TRS(new Vector3(0,.38f,-.13f),Quaternion.Euler(-(10+28*run)-4*Sin(game.clock*4),0,0),Vector3.one));
        // Arms reach for the bow grip and the drawn string; at rest the bow hangs low.
        float pull=aiming?Clamp01((game.draw-.04f)/.32f):0;
        Vector3 grip=aiming?new Vector3(-.03f,.34f,.42f):new Vector3(-.24f,.08f,.14f);
        var bowTurn=aiming?Quaternion.identity:Quaternion.Euler(-35,0,25);
        Vector3 tipUp=grip+bowTurn*new Vector3(0,.42f,-.2f),tipDown=grip+bowTurn*new Vector3(0,-.42f,-.2f);
        Vector3 nock=aiming?grip+new Vector3(0,0,-.2f-.24f*pull):(tipUp+tipDown)/2;
        void Limb(Vector3 from,Vector3 to,Mesh m,float thick=1){
            var d=to-from;if(d.sqrMagnitude<1e-6f)return;
            Draw(m,body*Matrix4x4.TRS(from,Quaternion.LookRotation(d),new Vector3(thick,thick,d.magnitude)));
        }
        Vector3 shoulderL=new Vector3(-.19f,.33f,0),shoulderR=new Vector3(.19f,.33f,0);
        Limb(shoulderL,grip,sleeve);Limb(shoulderR,aiming?nock+new Vector3(.02f,0,0):new Vector3(.24f,.06f,.05f),sleeve);
        Draw(hand,body*Matrix4x4.Translate(grip));
        Draw(hand,body*Matrix4x4.Translate(aiming?nock+new Vector3(.02f,0,0):new Vector3(.24f,.06f,.05f)));
        Draw(bow,body*Matrix4x4.TRS(grip,bowTurn,Vector3.one));
        Limb(tipUp,nock,rope);Limb(tipDown,nock,rope);
        if(aiming&&pull>.15f){
            var arrowPose=body*Matrix4x4.TRS(nock+new Vector3(0,0,.3f),Quaternion.identity,Vector3.one*.42f);
            Graphics.DrawMesh(shaft,arrowPose,wood,0,cam);Graphics.DrawMesh(head,arrowPose,steel,0,cam);Graphics.DrawMesh(fletch,arrowPose,feather,0,cam);
        }
        // The ore she carries, stacked on her back like Kingshot's coin piles.
        int pile=Min(18,CeilToInt(game.ore/20));
        for(int i=0;i<pile;i++){
            var spot=new Vector3((i%2==0?-.04f:.05f),.48f+i*.075f,-.24f-.02f*(i%3));
            Draw(rock,body*Matrix4x4.TRS(spot,Quaternion.Euler(i*37,i*61,i*13),Vector3.one*.17f));
        }
    }
    void Castle(float time){
        float shake=game.hurt>0?Sin(time*70)*.03f:0;
        float s=1.32f*view;
        var feet=Pixel(Siege.Gate);
        Sprite(quad,shade,feet+new V(12,10)*s,213*s,134*s,Depth(feet.y)+2);
        var pose=Matrix4x4.TRS(Floor(Siege.Gate)+new Vector3(shake,0,0)*s,Quaternion.identity,Vector3.one*s);
        tint.SetColor("_Tint",game.hurt>0?Color.Lerp(Color.white,new Color(1,.62f,.58f),.5f+.5f*Sin(time*18)):Color.white);
        Graphics.DrawMesh(castle,pose,solid,0,cam,0,tint);
    }
    void Ore(){
        foreach(var l in game.loot){
            var at=Pixel(l.p);
            Sprite(quad,shade,at,26*zoom,9*zoom,Depth(at.y)+.03f);
            var pose=Matrix4x4.TRS(Floor(l.p)+Vector3.up*(.16f+l.h*.55f)*zoom,Quaternion.Euler(l.spin,l.spin*.6f,0),Vector3.one*.3f*zoom);
            Graphics.DrawMesh(rock,pose,solid,0,cam);
        }
    }
}
