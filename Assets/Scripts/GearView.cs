using UnityEngine;
using static UnityEngine.Mathf;
using P=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

public partial class Frontier {
    Camera showcase;
    RenderTexture gearImage;
    Mesh displayedMesh;
    Gear shown;
    float rotation;
    // This camera only receives the single preview draw. It never sees the battlefield.
    void RenderGear(Gear g,float angle){
        if(!showcase){
            var go=new GameObject("Equipment preview");
            go.transform.SetParent(transform,false);
            showcase=go.AddComponent<Camera>();showcase.enabled=false;
            showcase.clearFlags=CameraClearFlags.SolidColor;showcase.backgroundColor=Color.clear;
            showcase.orthographic=true;showcase.orthographicSize=1.18f;
            showcase.cullingMask=1<<30;showcase.allowHDR=false;
            showcase.transform.SetPositionAndRotation(new P(0,0,-6),Q.identity);
            gearImage=new RenderTexture(320,320,24,RenderTextureFormat.ARGB32){antiAliasing=4};
            showcase.targetTexture=gearImage;
        }
        if(shown!=g){
            if(displayedMesh)Destroy(displayedMesh);
            displayedMesh=Showpiece(g);shown=g;
        }
        var turn=Q.Euler(-17,0,g.slot==2?-28:0)*Q.Euler(0,angle,0);
        var pose=Matrix4x4.TRS(P.zero,turn,P.one)*Matrix4x4.Translate(-displayedMesh.bounds.center);
        Graphics.DrawMesh(displayedMesh,pose,huntress,30,showcase);
        showcase.Render();
    }
    void LateUpdate(){
        var item=armoryOpen?selected:chestMap||mode==ScreenMode.Play&&game.phase==Siege.Phase.Won?reward:null;
        if(item==null)return;
        if(item!=shown)rotation=item.slot==2?65:22;
        rotation=(rotation+Time.unscaledDeltaTime*36)%360;
        RenderGear(item,rotation);
    }
    void OnDestroy(){
        if(displayedMesh)Destroy(displayedMesh);
        if(gearImage){if(showcase)showcase.targetTexture=null;gearImage.Release();Destroy(gearImage);}
    }
    void DrawGear(Gear g,Rect r){
        float d=Min(r.width,r.height);
        var c=r.center;
        RectAt(c.x-d*.49f,c.y-d*.49f,d*.98f,d*.98f,g.Color,.2f,d/2);
        RectAt(c.x-d*.46f,c.y-d*.46f,d*.92f,d*.92f,Deep,.9f,d/2);
        if(shown==g&&gearImage)GUI.DrawTexture(new Rect(c.x-d/2,c.y-d/2,d,d),gearImage);
    }
    static Mesh Showpiece(Gear g){
        var k=new Kit();
        int enamel=g.Color,metal=g.quality<1?0xA7B5C9:Gilt;
        const int edge=0x382941,light=0xFFF5BB;
        void Ring(float y,float r,float h,int color)=>k.Disc(P.up*y,r,h,20,edge,color);
        void Jewel(P p,float r){
            k.Oval(p.x,p.y,p.z,r*1.2f,r*1.42f,r*.71f,metal);
            k.Oval(p.x,p.y,p.z-r*.4f,r,r*1.18f,r*.6f,enamel,6);
            k.Oval(p.x-r*.29f,p.y+r*.48f,p.z-r*.85f,r*.18f,r*.19f,r*.13f,light);
        }
        if(g.slot==0){
            // Hollow circlet and a flared, alternating row of points.
            for(int i=0;i<24;i++){
                P Rim(int n,float radius,float y)=>Q.Euler(0,n*15,0)*new P(0,y,-radius);
                float Top(int n)=>n%2==1?.09f:n%4==0?.6f:.36f;
                var a=Rim(i,.74f,-.25f);var b=Rim(i+1,.74f,-.25f);
                var c=Rim(i,.83f,Top(i));var d=Rim(i+1,.83f,Top(i+1));
                k.Quad(a,c,d,b,0x995529);k.Quad(b,d,c,a,metal);
                if(i%4==0)k.Oval(c.x,c.y,c.z,.067f,.067f,.067f,light);
                if(i%2==0){
                    var p=Rim(i,.77f,-.04f);
                    k.Oval(p.x,p.y,p.z,.088f,.135f,.088f,enamel);
                }
            }
            Ring(-.26f,.792f,.075f,metal);Ring(-.18f,.759f,.08f,DarkLeaf);
            Jewel(new P(0,.115f,-.8f),.154f);
        }else if(g.slot==1){
            void Plate(float a,float r,float b,float w,int color)=>
                k.Band(P.up*a,r,r*.67f,P.up*b,w,w*.67f,color);
            Plate(-.72f,.61f,-.63f,.6f,metal);
            Plate(-.63f,.6f,-.31f,.46f,DarkLeaf);
            Plate(-.31f,.48f,.36f,.66f,enamel);
            Plate(.36f,.66f,.63f,.29f,edge);
            Ring(.64f,.325f,.085f,metal);
            Plate(-.39f,.52f,-.25f,.51f,Hide);
            for(int s=-1;s<=1;s+=2){
                k.Oval(s*.65f,.35f,0,.32f,.215f,.46f,metal);
                k.Oval(s*.65f,.423f,0,.313f,.22f,.46f,DarkLeaf);
                k.Oval(s*.65f,.49f,0,.28f,.18f,.415f,enamel);
                k.Band(new P(0,.02f,-.409f),.048f,.04f,new P(s*.47f,.385f,-.322f),.07f,.04f,metal);
            }
            Jewel(new P(0,.16f,-.453f),.133f);
            Jewel(new P(0,-.315f,-.367f),.071f);
        }else if(g.slot==2){
            P Limb(int j){
                float u=Abs(j)/12f;
                return new P(0,j*.081f,.29f-.66f*u*u+.15f*Pow(u,8));
            }
            for(int i=-12;i<12;i++){
                float w=Abs(i)<3?.057f:.04f;
                k.Band(Limb(i),w,w*1.48f,Limb(i+1),w,w*1.48f,
                    Abs(i)<2?Hide:Abs(i)%3==0?metal:enamel);
            }
            k.Band(Limb(-12),.009f,.009f,Limb(12),.009f,.009f,light,6);
            for(int s=-1;s<=1;s+=2){
                var p=Limb(s*9);Jewel(p,.086f);
                k.Oval(0,s*.97f,Limb(12).z,.053f,.071f,.053f,metal);
            }
        }else{
            for(int s=-1;s<=1;s+=2){
                float x=s*.39f,z=s*.11f;
                P At(float y)=>new P(x,y,z);
                k.Oval(x,-.62f,z-.17f,.325f,.16f,.556f,edge);
                k.Oval(x,-.5f,z-.17f,.312f,.234f,.54f,Hide);
                k.Band(At(-.52f),.275f,.304f,At(.585f),.34f,.36f,Hide);
                k.Band(At(.09f),.316f,.35f,At(.56f),.349f,.382f,enamel);
                k.Disc(At(.6f),.4f,.114f,12,metal,edge);
                k.Disc(At(-.25f),.327f,.075f,12,metal,Hide);
                Jewel(new P(x,.135f,z-.35f),.115f);
            }
        }
        return k.Bake();
    }
}
