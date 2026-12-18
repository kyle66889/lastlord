using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
using P=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;
using M=UnityEngine.Matrix4x4;

public partial class Frontier {
    // Rings run from the lower edge to the upper edge. Each band can have its own colour.
    partial class Kit {
        public void Band(P a,float x,float z,P b,float u,float w,int col,int sides=12){
            P Point(int i,float width,float depth){
                float t=i*2*PI/sides;return new P(Cos(t)*width,0,Sin(t)*depth);
            }
            for(int i=0;i<sides;i++){
                var l=a+Point(i,x,z);var r=a+Point(i+1,x,z);
                var h=b+Point(i,u,w);var j=b+Point(i+1,u,w);
                if(x>0)Tri(l,h,r,col);
                if(u>0)Tri(r,h,j,col);
            }
        }
        public void Oval(float x,float y,float z,float a,float b,float d,int color,int n=8){
            for(int i=0;i<6;i++){
                float l=(i-3)*PI/6,h=(i-2)*PI/6;
                Band(new P(x,y+b*Sin(l),z),a*Cos(l),d*Cos(l),new P(x,y+b*Sin(h),z),a*Cos(h),d*Cos(h),color,n);
            }
        }
    }
    const int Jade=0x158361,DarkLeaf=0x0D493F,Gilt=0xFFCA54,Braid=0xED9236,
        Honey=0xFFCA66,Hide=0x68352B,Shadow=0x272035,Flesh=0xFFBD89;
    Mesh bodice,faceMesh,tail,cloak,thigh,boot,arm,bracer,hand,longbow,stringMesh;
    Material huntress;
    float pace,lean,aimTurn;
    V lastFoot;
    void BuildArcher(){
        huntress=new Material(solid);
        huntress.SetColor("_Rim",new Color(1,.8f,.47f,.26f));
        var k=new Kit();
        void Band(float y,float x,float z,float h,float w,float d,int c)=>
            k.Band(P.up*y,x,z,P.up*h,w,d,c);
        // Tunic, waist cinch, leather baldric and gold-edged pauldrons.
        Band(-.13f,.245f,.19f,-.1f,.24f,.185f,Gilt);
        Band(-.1f,.24f,.185f,.09f,.153f,.126f,DarkLeaf);
        Band(.07f,.16f,.13f,.39f,.21f,.15f,Jade);
        Band(.39f,.21f,.15f,.52f,.09f,.08f,DarkLeaf);
        Band(.01f,.195f,.163f,.093f,.176f,.149f,Hide);
        k.Band(new P(-.142f,.07f,.112f),.036f,.028f,new P(.151f,.44f,.125f),.042f,.033f,Hide);
        k.Oval(0,.05f,.16f,.06f,.046f,.023f,Gilt);
        k.Oval(0,.47f,0,.253f,.083f,.198f,0x20A77C);
        k.Oval(0,.433f,.187f,.049f,.055f,.03f,Gilt);
        for(int s=-1;s<=1;s+=2){
            k.Oval(s*.215f,.38f,0,.114f,.09f,.15f,Gilt);
            k.Oval(s*.215f,.411f,0,.112f,.085f,.149f,DarkLeaf);
        }
        // Quiver runs diagonally across her back.
        k.Band(new P(-.12f,.01f,-.16f),.075f,.08f,new P(.255f,.52f,-.2f),.1f,.09f,Hide);
        for(int i=0;i<3;i++){
            var p=new P(.21f+i*.05f,.47f,-.2f);
            var v=new P(.12f,.17f+.04f*(i%2),0);
            k.Band(p,.012f,.012f,p+v,.012f,.012f,Gilt);
            k.Band(p+v*.7f,.015f,.018f,p+v,.031f,.023f,0xEC4230);
        }
        bodice=k.Bake();k=new Kit();
        // Swept golden fringe, pointed ears and a green jewelled circlet.
        k.Oval(0,.21f,.026f,.225f,.255f,.219f,Flesh,14);
        k.Oval(0,.304f,-.051f,.256f,.25f,.243f,Braid,14);
        k.Oval(0,.375f,-.049f,.252f,.2f,.25f,Honey,14);
        k.Oval(0,.383f,-.02f,.264f,.056f,.251f,DarkLeaf,16);
        k.Oval(0,.36f,-.02f,.264f,.022f,.254f,Gilt,16);
        k.Oval(0,.37f,.235f,.044f,.058f,.024f,0x30EFBB);
        for(int s=-1;s<=1;s+=2){
            k.Band(new P(s*.187f,.13f,0),.048f,.064f,new P(s*.368f,.285f,-.09f),0,0,Flesh);
            k.Oval(s*.237f,.128f,.011f,.023f,.04f,.023f,Gilt);
            k.Band(new P(s*.154f,-.03f,.105f),0,0,new P(s*.196f,.327f,.105f),.069f,.085f,Honey);
            k.Oval(.088f*s,.193f,.221f,.048f,.059f,.024f,Shadow);
            k.Oval(.088f*s,.186f,.24f,.032f,.042f,.014f,0x148066);
            k.Oval(.081f*s,.205f,.254f,.013f,.016f,.009f,0xFFFFFF);
            k.Band(new P(.04f*s,.245f,.241f),.019f,.013f,new P(.153f*s,.287f,.19f),.02f,.012f,0x713B26);
        }
        k.Oval(0,.09f,.218f,.037f,.009f,.011f,0xAC4934);
        k.Oval(0,.53f,-.193f,.105f,.083f,.104f,DarkLeaf);
        faceMesh=k.Bake();k=new Kit();
        k.Band(new P(0,-.42f,-.46f),0,0,new P(0,.024f,-.24f),.12f,.13f,Braid);
        k.Band(new P(0,.024f,-.24f),.12f,.13f,new P(0,.15f,-.154f),.095f,.09f,Honey);
        k.Oval(0,.053f,-.102f,.113f,.115f,.158f,Honey);
        k.Oval(0,0,0,.096f,.076f,.098f,Gilt);
        tail=k.Bake();k=new Kit();
        for(int i=-2;i<=2;i++){
            var end=new P(.098f*i,-.59f+Abs(i)*.05f,-.12f-.035f*(i%2));
            k.Band(end,.062f,.032f,new P(.067f*i,0,0),.057f,.05f,i%2==0?Jade:DarkLeaf,6);
            k.Band(end-P.up*.033f,.057f,.032f,end,.062f,.032f,Gilt,6);
        }
        cloak=k.Bake();k=new Kit();
        k.Oval(0,-.156f,0,.099f,.231f,.108f,Shadow);
        thigh=k.Bake();k=new Kit();
        Band(-.344f,.068f,.079f,-.036f,.097f,.106f,Hide);
        Band(-.081f,.105f,.115f,-.034f,.105f,.116f,Gilt);
        k.Oval(0,-.006f,0,.098f,.088f,.104f,0x473035);
        k.Oval(0,-.35f,.045f,.094f,.085f,.162f,0x3A2632);
        k.Oval(0,-.318f,.068f,.09f,.054f,.126f,Hide);
        boot=k.Bake();k=new Kit();
        // Arm segments use local +Y from joint to joint.
        k.Oval(0,.5f,0,.075f,.6f,.076f,Jade);
        arm=k.Bake();k=new Kit();
        Band(0,.076f,.077f,1,.055f,.055f,Hide);
        Band(.1f,.081f,.082f,.22f,.08f,.08f,Gilt);
        Band(.83f,.067f,.067f,.96f,.066f,.066f,Gilt);
        bracer=k.Bake();k=new Kit();
        k.Oval(0,0,0,.068f,.07f,.076f,Flesh);
        hand=k.Bake();k=new Kit();
        for(int i=-10;i<10;i++){
            P Curve(int j)=>new P(0,j*.063f,-.31f*Pow(Abs(j)*.1f,1.7f));
            float r=Abs(i)<2?.032f:.023f;
            k.Band(Curve(i),r,r,Curve(i+1),r,r,Abs(i)<2?Hide:Abs(i)%4==0?DarkLeaf:Gilt,6);
        }
        longbow=k.Bake();k=new Kit();
        k.Band(P.zero,.007f,.007f,P.up,.007f,.007f,0xFFF3C5,4);
        stringMesh=k.Bake();
    }
    // Calibrated against the visible infantry silhouette (excluding transparent atlas margins).
    const float StandingHeight=117.4f;
    static float ArcherScale(V at)=>InfantryHeight*1.1f*FieldScale(at)/StandingHeight;
    void Archer(float dt){
        var at=game.lord;var travel=at-lastFoot;lastFoot=at;
        float dist=travel.magnitude;
        if(dt>0){
            pace=Lerp(pace,Clamp01(dist/(dt*Armory.WalkSpeed)),1-Exp(-dt*11));
            bool aiming=(game.pull>0||game.draw<.32f)&&game.aim.sqrMagnitude>.01f;
            var look=Heading(at,dist>.001f?travel:aiming?game.aim:V.zero);
            float before=yaw;
            var target=Heading(at,game.aim);
            float azimuth=Atan2(target.x,target.z)*Rad2Deg;
            float course=Atan2(look.x,look.z)*Rad2Deg;
            // When firing behind her she backpedals, keeping the spine within its turning range.
            bool reverse=aiming&&Abs(DeltaAngle(course,azimuth))>106;
            stride+=dist*4.9f*(reverse?-1:1);
            if(reverse)course+=180;
            if(aiming)course=azimuth+Clamp(DeltaAngle(azimuth,course),-58,58);
            if(look.sqrMagnitude>.0001f)yaw=MoveTowardsAngle(yaw,course,dt*720);
            lean=Lerp(lean,Clamp(DeltaAngle(before,yaw)/(dt*500),-1,1),1-Exp(-dt*9));
            float turn=aiming?Clamp(DeltaAngle(yaw,azimuth),-62,62):0;
            aimTurn=MoveTowards(aimTurn,turn,dt*620);
        }
        V feet=Pixel(at);
        float size=zoom*ArcherScale(at);
        Sprite(quad,shade,feet+new V(4,1)*size,51*size,20*size,Depth(feet.y)+.45f);
        DrawHuntress(Floor(at)-cam.transform.forward*.42f,size,yaw,pace,stride,lean,aimTurn,game.clock,game.pull,Clamp01(1-game.draw/.29f));
    }
    void DrawHuntress(P pos,float scale3,float facing,float speed,float cycle,float bank,float aim,float time,float pull,float release){
        void Draw(Mesh m,M tr)=>Graphics.DrawMesh(m,tr,huntress,0,cam);
        M At(P p,Q q)=>M.TRS(p,q,P.one);
        var root=M.TRS(pos,Q.Euler(0,facing,0),P.one*scale3);
        float swing=Sin(cycle)*speed,breath=Sin(time*3)*(1-speed);
        float hip=.76f+.012f*breath+speed*(.055f*Abs(Sin(cycle))-.055f);
        var pelvis=root*At(new P(.03f*swing,hip,0),Q.Euler(0,8*swing,3*swing));
        // Solve knee angle from planted ankle and hip. The recovery foot lifts behind the body.
        for(int s=-1;s<=1;s+=2){
            float phase=cycle+(s<0?PI:0);
            float lift=Max(0,Cos(phase))*speed;
            float z=Sin(phase)*.295f*speed+s*.076f*(1-speed);
            float drop=hip-.082f-.235f*lift;
            float bend=Acos(Clamp(Sqrt(z*z+drop*drop)/.7f,0,1))*Rad2Deg;
            float flex=Atan2(z,drop)*Rad2Deg;
            var upper=pelvis*At(new P(s*.102f,0,0),Q.Euler(-flex-bend,0,4*s));
            Draw(thigh,upper);
            Draw(boot,upper*At(P.down*.35f,Q.Euler(bend*2,0,0)));
        }
        float draw=SmoothStep(0,1,Clamp01(Max(pull,release)*2));
        var spine=pelvis*At(P.zero,Q.Euler(speed*11+breath,-(16-8*draw)*swing+aim+27*draw,-bank*12-3*swing));
        Draw(bodice,spine);
        var neck=spine*At(P.up*.49f,Q.Euler(-17-9*speed,-27*draw+7*swing,bank*5));
        Draw(faceMesh,neck);
        Draw(tail,neck*At(new P(0,.54f,-.196f),Q.Euler(6*breath+speed*(25+15*Sin(cycle*2-.6f)),18*swing+bank*20,0)));
        Draw(cloak,spine*At(new P(0,.43f,-.162f),Q.Euler(12+speed*(26+9*Sin(cycle*2-.9f))+4*breath,-12*swing,0)));
        void Link(Mesh mesh,P a,P b){
            P dir=b-a;
            Draw(mesh,spine*M.TRS(a,Q.FromToRotation(P.up,dir),new P(1,dir.magnitude,1)));
        }
        var turn=Q.Euler(0,-27*draw,0);
        P grip=P.Lerp(new P(-.34f,.09f,.21f+.19f*swing),turn*new P(-.075f,.375f,.609f),draw);
        Q bowRot=turn*Q.Euler(-12*(1-draw),0,56-44*draw);
        P nock=grip+bowRot*new P(0,0,-.31f-.26f*pull);
        Draw(longbow,spine*At(grip,bowRot));
        if(pull>.05f){
            var arrow=spine*M.TRS(nock+turn*P.forward*.47f,turn,P.one*.84f);
            Graphics.DrawMesh(shaft,arrow,wood,0,cam);
            Graphics.DrawMesh(head,arrow,steel,0,cam);
            Graphics.DrawMesh(fletch,arrow,feather,0,cam);
        }
        for(int s=-1;s<=1;s+=2){
            Link(stringMesh,nock,grip+bowRot*new P(0,s*.63f,-.31f));
            P shoulder=new P(s*.22f,.365f,0);
            P wrist=s<0?grip:P.Lerp(new P(.281f,.075f,.18f-.23f*swing),nock,draw);
            P elbow=(shoulder+wrist)*.5f+P.Lerp(new P(s*.085f,-.088f,-.146f),s<0?new P(-.045f,-.03f,0):new P(.233f,.014f,-.095f),draw);
            Link(arm,shoulder,elbow);Link(bracer,elbow,wrist);
            Draw(hand,spine*At(wrist,Q.identity));
        }
    }
}
