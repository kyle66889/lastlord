using UnityEngine;
// The campaign: the stages on the world map, and the player's save (who the lord is, how far
// they have got, the stars won on each stage). Pure data, no drawing; Meta.cs shows it.
public static class Campaign {
    public const int ReplayXp=50;
    public static readonly int[] Waves={3,4,4,5,5,6};
    public static readonly int[] Caps={2,2,3,3,4,5};
    public static readonly string[] Unlocks={"箭塔","火炮","冰塔","火焰塔","四级防御塔","五级防御塔"};
    public sealed class Stage {
        public string name, blurb;
        public int map;        // battlefield painting and routes (Siege map)
        public float hard;     // enemy health multiplier
        public Vector2 spot;   // node on the world map: x across the 720 canvas, y down from the map top
        public int landmark;   // Riders.png cell drawn at the node
    }
    // The world map is a tall strip, Height canvas units, explored from the bottom up.
    public const float Height=2400;
    // Stages 3 to 6 reuse the two battlefields with tougher troops until their own maps exist.
    public static readonly Stage[] Stages={
        new Stage{name="青松峡谷",blurb="王国的第一道防线，守住峡谷的弯道",map=0,hard=1f,spot=new Vector2(250,2100),landmark=12},
        new Stage{name="赤枫双隘",blurb="两条山道同时来敌，分兵把守",map=1,hard=1f,spot=new Vector2(470,1740),landmark=8},
        new Stage{name="落日河谷",blurb="敌军在河谷集结，攻势更猛",map=0,hard=1.35f,spot=new Vector2(280,1380),landmark=10},
        new Stage{name="寒鸦关",blurb="北境关隘，精英部队压境",map=1,hard=1.6f,spot=new Vector2(460,1020),landmark=9},
        new Stage{name="黑石要塞",blurb="夺回要塞，打开通往王城的路",map=0,hard=1.9f,spot=new Vector2(260,660),landmark=11},
        new Stage{name="王城决战",blurb="最后的领主，最后一战",map=1,hard=2.3f,spot=new Vector2(400,300),landmark=12},
    };
    // Stars for a win, from how much of the castle is left standing.
    public static int Stars(int gate,int hp)=>gate<=0?0:gate*5>=hp*4?3:gate*5>=hp*2?2:1;
}

public sealed class Profile {
    public Armory hero=new Armory();
    public string name="";
    public int crest;          // family colour, index into Crests
    public int cleared;        // stages won so far; stage index cleared is the frontier
    public int[] stars=new int[Campaign.Stages.Length];
    public int[] openedChests=new int[Campaign.Stages.Length];
    public const int DailyLimit=10;
    public int checkDay,remaining;
    public static int Today{
        get{var d=System.DateTime.Now;return d.Year*10000+d.Month*100+d.Day;}
    }
    public int Tickets(int day)=>day==checkDay?remaining:0;
    public bool CheckIn(int day){
        if(day<=checkDay)return false;
        checkDay=day;remaining=DailyLimit;return true;
    }
    int activeStage=-1;
    public bool Enter(int i,int day){
        if(!Open(i)||Tickets(day)<=0)return false;
        remaining--;activeStage=i;return true;
    }
    public bool Claimed(int i,int tier)=>(openedChests[i]&(1<<tier))!=0;
    public bool Pending(int i)=>openedChests[i]!=(1<<stars[i])-1;
    public Gear Claim(int i,int tier,System.Random rng,out int xp,out int stones){
        xp=stones=0;
        if(i<0||!Open(i)||tier<0||tier>=stars[i]||Claimed(i,tier))return null;
        var item=Gear.Roll(i,true,rng);
        item.quality=Mathf.Max(item.quality,tier);
        xp=100+20*i+40*tier+rng.Next(21);
        stones=10+5*tier+rng.Next(11);
        hero.Grant(xp,stones,item);
        openedChests[i]|=1<<tier;
        return item;
    }
    public static readonly int[] Crests={0x2E5BC8,0xC8392E,0x2E9E5B,0xD9A63A};
    public static readonly string[] CrestNames={"宝蓝","赤红","翠绿","鎏金"};
    public bool Exists=>name.Length>0;
    public int Frontier=>Mathf.Min(cleared,Campaign.Stages.Length-1);
    public bool Open(int i)=>i>=0&&i<=cleared&&i<Campaign.Stages.Length;
    public int TotalStars{get{int n=0;foreach(var s in stars)n+=s;return n;}}
    public static Profile Load(){
        var p=new Profile{name=PlayerPrefs.GetString("lord.name",""),crest=PlayerPrefs.GetInt("lord.crest"),cleared=PlayerPrefs.GetInt("lord.cleared")};
        if(PlayerPrefs.HasKey("lord.hero"))p.hero=JsonUtility.FromJson<Armory>(PlayerPrefs.GetString("lord.hero"));
        else p.hero.level=1+Mathf.Clamp(PlayerPrefs.GetInt("valor"),0,10);
        var saved=PlayerPrefs.GetString("lord.stars","").Split(',');
        for(int i=0;i<p.stars.Length&&i<saved.Length;i++)int.TryParse(saved[i],out p.stars[i]);
        var chests=PlayerPrefs.GetString("lord.chests","").Split(',');
        for(int i=0;i<p.stars.Length&&i<chests.Length;i++)int.TryParse(chests[i],out p.openedChests[i]);
        p.checkDay=PlayerPrefs.GetInt("daily.date");
        p.remaining=Mathf.Clamp(PlayerPrefs.GetInt("daily.left"),0,DailyLimit);
        return p;
    }
    public void Save(){
        PlayerPrefs.SetInt("daily.date",checkDay);PlayerPrefs.SetInt("daily.left",remaining);
        PlayerPrefs.SetString("lord.chests",string.Join(",",openedChests));
        PlayerPrefs.SetString("lord.hero",JsonUtility.ToJson(hero));
        PlayerPrefs.SetString("lord.name",name);PlayerPrefs.SetInt("lord.crest",crest);
        PlayerPrefs.SetInt("lord.cleared",cleared);PlayerPrefs.SetString("lord.stars",string.Join(",",stars));
        PlayerPrefs.Save();
    }
    // Records a win; returns true when it opened a new stage.
    public bool Win(int stage,int earned,out bool replay){
        replay=false;
        if(stage!=activeStage||stage<0||earned<1||earned>3)return false;
        activeStage=-1;
        // Only a stage already mastered before this win pays repeat XP.
        if(stars[stage]==3){
            replay=true;
            hero.GainXp(Campaign.ReplayXp);
            return false;
        }
        stars[stage]=Mathf.Max(stars[stage],earned);
        bool opened=stage==cleared&&cleared<Campaign.Stages.Length;
        if(opened)cleared++;
        return opened;
    }
    public void Reset(){
        activeStage=-1;
        // Daily attempts belong to the installation, so creating a new lord cannot refill them.
        openedChests=new int[Campaign.Stages.Length];PlayerPrefs.DeleteKey("lord.chests");
        hero=new Armory();PlayerPrefs.DeleteKey("lord.hero");
        name="";crest=0;cleared=0;stars=new int[Campaign.Stages.Length];
        PlayerPrefs.DeleteKey("lord.name");PlayerPrefs.DeleteKey("lord.crest");
        PlayerPrefs.DeleteKey("lord.cleared");PlayerPrefs.DeleteKey("lord.stars");PlayerPrefs.SetInt("valor",0);PlayerPrefs.Save();
    }
}
