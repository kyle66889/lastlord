using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
// Low-poly 3D models built in code with flat-shaded vertex colours (Facets shader): the archer
// hero (separate parts, animated), the castle, the gold mines and the gold coins that pop out of
// mines and fallen enemies.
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
        // Short cylinder (a coin or a wheel): axis along the turn's up, both faces capped.
        public void Disc(Vector3 c,float r,float h,int sides,int rim,int face,Quaternion? turn=null){
            var q=turn??Quaternion.identity;Vector3 up=q*Vector3.up*(h/2);
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                var p0=c+q*new Vector3(Cos(a0)*r,0,Sin(a0)*r);var p1=c+q*new Vector3(Cos(a1)*r,0,Sin(a1)*r);
                Quad(p0-up,p0+up,p1+up,p1-up,rim);
                Tri(c+up,p1+up,p0+up,face);Tri(c-up,p0-up,p1-up,face);
            }
        }
        // Box with chamfered edges and corners: the extra facets catch the light like a rounded bevel.
        // bevel is the chamfer width as a fraction of the smallest side.
        public void Bevel(Vector3 center,Vector3 size,int col,float bevel=.28f,Quaternion? turn=null){
            var q=turn??Quaternion.identity;Vector3 h=size/2;
            float b=Min(h.x,Min(h.y,h.z))*bevel*2;
            // Corner (sx,sy,sz) has one vertex on each of the three faces that meet there.
            Vector3 P(int sx,int sy,int sz,int axis)=>new Vector3(
                sx*(axis==0?h.x:h.x-b),sy*(axis==1?h.y:h.y-b),sz*(axis==2?h.z:h.z-b));
            void Face(Vector3 a,Vector3 d,Vector3 e){
                // Wind every triangle outward (the shape is convex round its own centre).
                if(Vector3.Dot(Vector3.Cross(d-a,e-a),a+d+e)<0){var s=d;d=e;e=s;}
                Tri(center+q*a,center+q*d,center+q*e,col);
            }
            void Four(Vector3 a,Vector3 d,Vector3 e,Vector3 f){Face(a,d,e);Face(a,e,f);}
            int[] u={-1,-1,1,1},w={-1,1,1,-1};
            for(int s=-1;s<=1;s+=2){
                Four(P(s,u[0],w[0],0),P(s,u[1],w[1],0),P(s,u[2],w[2],0),P(s,u[3],w[3],0));
                Four(P(u[0],s,w[0],1),P(u[1],s,w[1],1),P(u[2],s,w[2],1),P(u[3],s,w[3],1));
                Four(P(u[0],w[0],s,2),P(u[1],w[1],s,2),P(u[2],w[2],s,2),P(u[3],w[3],s,2));
            }
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                Four(P(-1,i,j,1),P(1,i,j,1),P(1,i,j,2),P(-1,i,j,2));
                Four(P(i,-1,j,0),P(i,1,j,0),P(i,1,j,2),P(i,-1,j,2));
                Four(P(i,j,-1,0),P(i,j,1,0),P(i,j,1,1),P(i,j,-1,1));
                for(int k=-1;k<=1;k+=2)Face(P(i,j,k,0),P(i,j,k,1),P(i,j,k,2));
            }
        }
        public Mesh Bake(){
            var m=new Mesh();m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
    Mesh torso,skull,cape,leg,sleeve,hand,bow,rope,coin,goldMine,castle;
    Material solid,heroic;
    // Model scale: about 80 px tall on screen, a bit taller than a goblin next to her (about 65 px) and well under a tower.
    const float Hero=1.14f;
    float yaw=180,stride;
    // Archer palette: royal blue armour, clean leather straps and matte gold trim (see docs/美术与UI规范.md).
    const int Tunic=0x2E5BC8,Plate=0x4A80E8,Hood=0x3A6FDB,Cloak=0x1F3C8F,Skin=0xF3C49C,Hair=0xF2D06B,Pants=0x2C3550,BootLeather=0x6B4226,Leather=0x7E4C27,GoldTrim=0xD9A63A;
    void BuildModels(){
        solid=new Material(crystal);solid.SetColor("_Tint",Color.white);solid.renderQueue=3000;
        // The hero gets a crisp cool rim so she stands out from the grass and the dark enemies.
        heroic=new Material(solid);heroic.SetColor("_Rim",new Color(.78f,.92f,1f,.75f));
        var k=new Kit();
        // Torso, pivot at the hips.
        k.Ball(new Vector3(0,.21f,0),new Vector3(.165f,.226f,.134f),Tunic);
        k.Ball(new Vector3(0,.25f,.07f),new Vector3(.13f,.15f,.09f),Plate);
        k.Cone(new Vector3(0,-.03f,0),.2f,.38f,10,0x24479E);
        k.Prism(new Vector3(0,.065f,0),.164f,.056f,10,Leather);
        k.Bevel(new Vector3(0,.1f,.16f),new Vector3(.08f,.062f,.03f),GoldTrim);
        k.Ball(new Vector3(0,.36f,0),new Vector3(.224f,.082f,.158f),Hood);
        k.Bevel(new Vector3(0,.232f,.15f),new Vector3(.05f,.34f,.032f),Leather,.28f,Quaternion.Euler(0,0,38));
        k.Ball(new Vector3(0,.35f,.16f),Vector3.one*.05f,GoldTrim);
        for(int s=-1;s<=1;s+=2){
            k.Ball(new Vector3(s*.18f,.328f,0),new Vector3(.086f,.064f,.112f),GoldTrim);
            k.Ball(new Vector3(s*.18f,.35f,0),new Vector3(.084f,.064f,.11f),Plate);
        }
        k.Bevel(new Vector3(.07f,.26f,-.15f),new Vector3(.1f,.32f,.1f),Leather,.3f,Quaternion.Euler(0,0,-22));
        for(int i=0;i<3;i++)k.Box(new Vector3(.12f+i*.03f,.46f+i*.01f,-.15f),new Vector3(.03f,.1f,.03f),0xE5463A,Quaternion.Euler(0,0,-22));
        torso=k.Bake();
        k=new Kit();
        // Head, pivot at the neck: face, eyes, elf ears, hair and hood.
        k.Ball(new Vector3(0,.14f,0),new Vector3(.13f,.14f,.13f),Skin);
        k.Box(new Vector3(-.05f,.15f,.12f),new Vector3(.035f,.05f,.02f),0x1B2A4A);
        k.Box(new Vector3(.05f,.15f,.12f),new Vector3(.035f,.05f,.02f),0x1B2A4A);
        k.Tri(new Vector3(-.12f,.12f,.02f),new Vector3(-.26f,.22f,-.02f),new Vector3(-.12f,.18f,-.03f),Skin);
        k.Tri(new Vector3(-.12f,.12f,.02f),new Vector3(-.12f,.18f,-.03f),new Vector3(-.26f,.22f,-.02f),Skin);
        k.Tri(new Vector3(.12f,.12f,.02f),new Vector3(.12f,.18f,-.03f),new Vector3(.26f,.22f,-.02f),Skin);
        k.Tri(new Vector3(.12f,.12f,.02f),new Vector3(.26f,.22f,-.02f),new Vector3(.12f,.18f,-.03f),Skin);
        k.Ball(new Vector3(0,.17f,-.03f),new Vector3(.145f,.14f,.14f),Hair);
        k.Box(new Vector3(0,-.02f,-.1f),new Vector3(.24f,.3f,.07f),Hair);
        k.Ball(new Vector3(0,.22f,-.045f),new Vector3(.16f,.13f,.15f),Hood);
        // Gold-edged hood, temple curls and a swept red feather.
        k.Prism(new Vector3(0,.222f,-.045f),.162f,.026f,12,GoldTrim);
        k.Ball(new Vector3(0,.25f,.11f),new Vector3(.035f,.045f,.026f),0x38BDF8);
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
        k.Bevel(new Vector3(0,-.15f,0),new Vector3(.12f,.3f,.13f),Pants);
        k.Bevel(new Vector3(0,-.38f,.025f),new Vector3(.14f,.2f,.18f),BootLeather,.32f);
        k.Bevel(new Vector3(0,-.28f,.025f),new Vector3(.155f,.045f,.195f),GoldTrim,.3f);
        leg=k.Bake();
        k=new Kit();
        k.Bevel(new Vector3(0,0,.5f),new Vector3(.09f,.09f,1),Tunic,.3f);
        k.Bevel(new Vector3(0,0,.74f),new Vector3(.105f,.105f,.34f),Leather,.3f);
        k.Bevel(new Vector3(0,0,.89f),new Vector3(.112f,.112f,.07f),GoldTrim,.3f);
        sleeve=k.Bake();
        k=new Kit();
        k.Bevel(Vector3.zero,new Vector3(.075f,.075f,.075f),Skin,.35f);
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
        // Gold coin, 1 unit across: darker milled rim, raised face and a bright centre boss.
        k.Disc(Vector3.zero,.5f,.1f,18,0xB87A16,0xF2B630);
        k.Disc(Vector3.zero,.38f,.13f,18,0xD99A22,0xFFCF4A);
        k.Disc(Vector3.zero,.15f,.15f,10,0xF0B83A,0xFFF0A6);
        coin=k.Bake();
        goldMine=GoldMine();
        castle=Castle();
    }
    // Gold mine, about 1.2 units tall: a sandstone outcrop with a timbered adit and gold veins,
    // and in front of it a mine cart heaped with coins.
    static Mesh GoldMine(){
        var k=new Kit();var rng=new System.Random(11);
        const int Sand=0xC98652,Sand2=0xB0703F,Sand3=0xD99A62,Timber=0x6B4423,Timber2=0x80552E,Iron=0x5C6470;
        int[] golds={0xF2B630,0xFFCF4A,0xE0A324,0xFFDD6E};
        float R()=>(float)rng.NextDouble();
        k.Prism(new Vector3(0,0,.05f),.86f,.04f,12,0x6E5236,0x8A6A45);
        // Outcrop: overlapping rough boulders, bigger at the back.
        k.Ball(new Vector3(0,.52f,.3f),new Vector3(.62f,.56f,.42f),Sand,5,9,.22f,rng);
        k.Ball(new Vector3(-.5f,.3f,.18f),new Vector3(.38f,.34f,.36f),Sand2,4,8,.28f,rng);
        k.Ball(new Vector3(.52f,.26f,.2f),new Vector3(.36f,.3f,.34f),Sand3,4,8,.28f,rng);
        k.Ball(new Vector3(.25f,.86f,.35f),new Vector3(.3f,.26f,.28f),Sand3,4,7,.3f,rng);
        k.Ball(new Vector3(-.7f,.1f,-.15f),new Vector3(.16f,.12f,.15f),Sand2,3,6,.3f,rng);
        // Timbered adit in the front face.
        k.Box(new Vector3(0,.3f,-.08f),new Vector3(.36f,.5f,.06f),0x1E140E);
        k.Box(new Vector3(-.21f,.3f,-.12f),new Vector3(.07f,.58f,.07f),Timber);
        k.Box(new Vector3(.21f,.3f,-.12f),new Vector3(.07f,.58f,.07f),Timber);
        k.Box(new Vector3(0,.61f,-.13f),new Vector3(.58f,.08f,.09f),Timber2);
        k.Box(new Vector3(0,.68f,-.1f),new Vector3(.44f,.05f,.06f),Timber);
        // Gold veins glinting out of the rock.
        Vector3[] veins={new(-.48f,.5f,.0f),new(-.3f,.75f,.12f),new(.42f,.48f,.02f),new(.16f,1.02f,.2f),
            new(.6f,.3f,-.1f),new(-.62f,.28f,-.05f),new(.3f,.7f,.05f),new(-.12f,.95f,.15f)};
        for(int i=0;i<veins.Length;i++){
            k.Ball(veins[i],Vector3.one*(.07f+.04f*R()),golds[i%4],2,5,.4f,rng);
            k.Ball(veins[i]+new Vector3(.06f,-.04f,-.02f),Vector3.one*(.04f+.02f*R()),golds[(i+1)%4],2,4,.4f,rng);
        }
        // Mine cart: planked tub with iron bands on four wheels, rails beneath.
        var cart=new Vector3(.36f,0,-.5f);
        for(int s=-1;s<=1;s+=2)k.Box(cart+new Vector3(s*.12f,.03f,0),new Vector3(.035f,.03f,.7f),Iron);
        for(int i=0;i<4;i++)k.Box(cart+new Vector3(0,.02f,-.28f+i*.19f),new Vector3(.36f,.025f,.05f),Timber);
        k.Box(cart+new Vector3(0,.22f,0),new Vector3(.44f,.22f,.34f),Timber2);
        k.Box(cart+new Vector3(0,.22f,-.172f),new Vector3(.46f,.04f,.02f),Iron);
        k.Box(cart+new Vector3(0,.22f,.172f),new Vector3(.46f,.04f,.02f),Iron);
        k.Box(cart+new Vector3(0,.33f,0),new Vector3(.47f,.03f,.37f),Iron);
        for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)
            k.Disc(cart+new Vector3(sx*.235f,.09f,sz*.1f),.075f,.04f,8,0x3A3F48,0x7A828F,Quaternion.Euler(0,0,90));
        // A heap of loose coins over the rim.
        for(int i=0;i<46;i++){
            float u=R()*2-1,w=R()*2-1,top=.34f+.16f*(1-Mathf.Max(Abs(u),Abs(w)))+.05f*R();
            var at=cart+new Vector3(u*.2f,top,w*.15f);
            k.Disc(at,.06f,.014f,8,0xB87A16,golds[i%4],Quaternion.Euler(R()*70-35,R()*360,R()*70-35));
        }
        k.Ball(cart+new Vector3(-.05f,.52f,0),Vector3.one*.06f,0xFFDD6E,2,5,.4f,rng);
        // A few coins spilled on the ground.
        for(int i=0;i<7;i++){
            var at=cart+new Vector3(-.45f+R()*.3f,.012f,-.2f+R()*.35f);
            k.Disc(at,.06f,.014f,8,0xB87A16,golds[i%4],Quaternion.Euler(R()*16-8,R()*360,R()*16-8));
        }
        var mesh=k.Bake();
        // Darken the feet and crevices, warm the sunlit tops.
        var colors=mesh.colors32;var vertices=mesh.vertices;
        for(int i=0;i<vertices.Length;i++){
            float light=Clamp01(.25f+vertices[i].y*.9f);
            colors[i]=(Color)colors[i]*Color.Lerp(new Color(.55f,.5f,.55f),new Color(1.1f,1.03f,.95f),light);
        }
        mesh.colors32=colors;
        return mesh;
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
        void Draw(Mesh m,Matrix4x4 pose)=>Graphics.DrawMesh(m,pose,heroic,0,cam);
        // Chibi build, about 2.4 heads tall: short sturdy legs, a slightly smaller body, a big head.
        const float Hip=.42f,Trunk=.92f,Noggin=1.55f;
        var stocky=new Vector3(1.12f,Hip/.49f,1.08f);
        Draw(leg,root*Matrix4x4.TRS(new Vector3(-.09f,Hip,0),Quaternion.Euler(swing,0,0),stocky));
        Draw(leg,root*Matrix4x4.TRS(new Vector3(.09f,Hip,0),Quaternion.Euler(-swing,0,0),stocky));
        var lean=Quaternion.Euler(8*run+(aiming?4:0),0,0);
        var body=root*Matrix4x4.TRS(new Vector3(0,Hip,0),lean,Vector3.one*Trunk);
        Draw(torso,body);
        Draw(skull,body*Matrix4x4.TRS(new Vector3(0,.4f,0),Quaternion.Euler(-12,0,0),Vector3.one*(Noggin/Trunk)));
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
        // The gold she carries, two stacks of coins on her back that grow with her purse.
        int pile=Min(28,CeilToInt(game.ore/12));
        for(int i=0;i<pile;i++){
            int row=i/2;float side=i%2==0?-.075f:.075f;
            var spot=new Vector3(side+.012f*Sin(i*2.3f),.3f+row*.03f,-.24f-.01f*Cos(i*1.7f));
            Draw(coin,body*Matrix4x4.TRS(spot,Quaternion.Euler(4*Sin(i*1.3f),i*47,4*Cos(i)),new Vector3(.22f,.2f,.22f)));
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
    // Loose coins stand on edge and keep turning, so they glint and read as pickups.
    void Coins(){
        foreach(var l in game.loot){
            var at=Pixel(l.p);
            Sprite(quad,shade,at,22*zoom,8*zoom,Depth(at.y)+.03f);
            var turn=Quaternion.Euler(0,l.spin+game.clock*160,0)*Quaternion.Euler(90,0,0);
            var pose=Matrix4x4.TRS(Floor(l.p)+Vector3.up*(.17f+l.h*.55f)*zoom,turn,Vector3.one*.32f*zoom);
            Graphics.DrawMesh(coin,pose,solid,0,cam);
        }
    }
    void Mines(float time){
        for(int i=0;i<3;i++){
            var p=game.mines[i];var feet=Pixel(p);bool raided=game.raided[i];
            Sprite(quad,shade,feet+new V(4,-2)*zoom,118*zoom,46*zoom,Depth(feet.y)+.5f);
            tint.SetColor("_Tint",raided?Color.Lerp(Color.white,new Color(1,.55f,.5f),.5f+.5f*Sin(time*14)):Color.white);
            Graphics.DrawMesh(goldMine,Matrix4x4.TRS(Floor(p),Quaternion.Euler(0,-8,0),Vector3.one*zoom),solid,0,cam,0,tint);
            // A big coin turns above the mine, glowing gold (red while a wolf rider is raiding it).
            var pos=Floor(p)+Vector3.up*(1.45f+.08f*Sin(time*3+i))*zoom-cam.transform.forward*1.6f;
            Graphics.DrawMesh(coin,Matrix4x4.TRS(pos,Quaternion.Euler(0,time*120+i*50,0)*Quaternion.Euler(90,0,0),Vector3.one*.34f*zoom),solid,0,cam);
            LightAt(Pixel(p,1.45f),40*zoom,raided?0xFF6A4A:0xFFD45A);
        }
    }
}
