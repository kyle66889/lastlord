using UnityEngine;
// The campaign: the stages on the world map, and the player's save (who the lord is, how far
// they have got, the stars won on each stage). Pure data, no drawing; Meta.cs shows it.
public static class Campaign {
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
    public static int Stars(int gate,int hp)=>gate>=hp*.8f?3:gate>=hp*.4f?2:1;
}

public sealed class Profile {
    public Armory hero=new Armory();
    public string name="";
    public int crest;          // family colour, index into Crests
    public int cleared;        // stages won so far; stage index cleared is the frontier
    public int[] stars=new int[Campaign.Stages.Length];
    public static readonly int[] Crests={0x2E5BC8,0xC8392E,0x2E9E5B,0xD9A63A};
    public static readonly string[] CrestNames={"宝蓝","赤红","翠绿","鎏金"};
    public bool Exists=>name.Length>0;
    public int Frontier=>Mathf.Min(cleared,Campaign.Stages.Length-1);
    public bool Open(int i)=>i<=cleared&&i<Campaign.Stages.Length;
    public int TotalStars{get{int n=0;foreach(var s in stars)n+=s;return n;}}
    public static Profile Load(){
        var p=new Profile{name=PlayerPrefs.GetString("lord.name",""),crest=PlayerPrefs.GetInt("lord.crest"),cleared=PlayerPrefs.GetInt("lord.cleared")};
        if(PlayerPrefs.HasKey("lord.hero"))p.hero=JsonUtility.FromJson<Armory>(PlayerPrefs.GetString("lord.hero"));
        else p.hero.level=1+Mathf.Clamp(PlayerPrefs.GetInt("valor"),0,10);
        var saved=PlayerPrefs.GetString("lord.stars","").Split(',');
        for(int i=0;i<p.stars.Length&&i<saved.Length;i++)int.TryParse(saved[i],out p.stars[i]);
        return p;
    }
    public void Save(){
        PlayerPrefs.SetString("lord.hero",JsonUtility.ToJson(hero));
        PlayerPrefs.SetString("lord.name",name);PlayerPrefs.SetInt("lord.crest",crest);
        PlayerPrefs.SetInt("lord.cleared",cleared);PlayerPrefs.SetString("lord.stars",string.Join(",",stars));
        PlayerPrefs.Save();
    }
    // Records a win; returns true when it opened a new stage.
    public bool Win(int stage,int earned){
        stars[stage]=Mathf.Max(stars[stage],earned);
        bool opened=stage==cleared&&cleared<Campaign.Stages.Length;
        if(opened)cleared++;
        Save();return opened;
    }
    public void Reset(){
        hero=new Armory();PlayerPrefs.DeleteKey("lord.hero");
        name="";crest=0;cleared=0;stars=new int[Campaign.Stages.Length];
        PlayerPrefs.DeleteKey("lord.name");PlayerPrefs.DeleteKey("lord.crest");
        PlayerPrefs.DeleteKey("lord.cleared");PlayerPrefs.DeleteKey("lord.stars");PlayerPrefs.SetInt("valor",0);PlayerPrefs.Save();
    }
}
