using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace Sigilla
{
    public sealed class GameHud:MonoBehaviour
    {
        GameFlow game;Canvas canvas;RectTransform root;
        Font font,displayFont,boldFont;Texture2D meanderTexture;Image bossFill;Text bossLabel;GameObject bossHealth;
        Text hp,currency,phase,notice,dash,boons,power;
        Image healthFill,dashFill;
        GameObject departurePanel,cityPanel,coastPanel,priestPanel,merchantPanel,bossPanel,routeSanctuaryPanel,routeChallengePanel,routeBossPanel;Text direction; Image screenFade;
        bool currentMenu,currentPaused;
        readonly Color dark=new(.045f,.075f,.090f,.95f),border=new(.75f,.57f,.31f,1),cream=new(.99f,.94f,.83f,1), soft=new(.78f,.81f,.78f,1);
        public void Setup(GameFlow g){
            game=g;font=Resources.Load<Font>("Fonts/PTSans-Regular");if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");displayFont=Resources.Load<Font>("Fonts/Forum-Regular");if(!displayFont)displayFont=font;boldFont=Resources.Load<Font>("Fonts/PTSans-Bold");if(!boldFont)boldFont=font;MakeMeander();
            var es=new GameObject("Local UI input");es.transform.SetParent(transform,false);es.AddComponent<EventSystem>();es.AddComponent<InputSystemUIInputModule>();
            var cg=new GameObject("Sigilla screens");cg.transform.SetParent(transform,false);canvas=cg.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=10;
            var sc=cg.AddComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;sc.referenceResolution=new(1600,900);sc.matchWidthOrHeight=.5f;cg.AddComponent<GraphicRaycaster>();
        }
        RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size){
            var o=new GameObject(name,typeof(RectTransform));var r=o.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.pivot=new(.5f,.5f);r.anchoredPosition=pos;r.sizeDelta=size;return r;
        }
        RectTransform Full(string n,Transform p){var r=Rect(n,p,new(.5f,.5f),Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        Image ImageOn(RectTransform rt,Color c,bool ray=false){var im=rt.gameObject.AddComponent<Image>();im.color=c;im.raycastTarget=ray;return im;}
        Text Label(string n,Transform p,Vector2 anchor,Vector2 pos,Vector2 size,string value,int pt,Color c,TextAnchor align=TextAnchor.MiddleCenter,FontStyle style=FontStyle.Normal){
            var rt=Rect(n,p,anchor,pos,size);var tx=rt.gameObject.AddComponent<Text>();tx.font=pt>=35?displayFont:style==FontStyle.Bold?boldFont:font;tx.fontSize=pt;tx.fontStyle=FontStyle.Normal;tx.color=c;tx.alignment=align;tx.text=value;tx.horizontalOverflow=HorizontalWrapMode.Wrap;tx.verticalOverflow=VerticalWrapMode.Truncate;tx.raycastTarget=false;return tx;
        }
                void MakeMeander(){
            meanderTexture=new Texture2D(72,20,TextureFormat.RGBA32,false);meanderTexture.wrapMode=TextureWrapMode.Repeat;meanderTexture.filterMode=FilterMode.Bilinear;
            var pix=new Color32[72*20];Color32 gold=new(214,176,101,255);void Line(int x1,int y1,int x2,int y2){for(int y=Mathf.Min(y1,y2);y<=Mathf.Max(y1,y2);y++)for(int x=Mathf.Min(x1,x2);x<=Mathf.Max(x1,x2);x++)if(x>=0&&x<72&&y>=0&&y<20)pix[y*72+x]=gold;}
            for(int i=0;i<3;i++){int x=i*24;Line(x,2,x+18,3);Line(x+17,3,x+18,14);Line(x+5,13,x+18,14);Line(x+5,7,x+6,14);Line(x+5,7,x+12,8);Line(x+11,8,x+12,10);Line(x+21,3,x+22,18);Line(x+2,17,x+22,18);}
            meanderTexture.SetPixels32(pix);meanderTexture.Apply();
        }
        void Ornament(Transform p,Vector2 anchor,Vector2 pos,Vector2 size){
            var r=Rect("Greek key ornament",p,anchor,pos,size);var im=r.gameObject.AddComponent<RawImage>();im.texture=meanderTexture;im.uvRect=new Rect(0,0,size.x/72,1);im.color=new Color(1,1,1,.66f);im.raycastTarget=false;
        }
        RectTransform Panel(string n,Transform p,Vector2 size,Vector2 pos=default){
            var rt=Rect(n,p,new(.5f,.5f),pos,size);ImageOn(rt,dark,true);var rim=Rect("Gold upper rule",rt,new(.5f,1),new(0,-2),new(size.x,4));ImageOn(rim,border);Ornament(rt,new(.5f,0),new(0,13),new(size.x-32,14));return rt;
        }
        Button ButtonAt(Transform p,string label,Vector2 at,Vector2 size,Action action,bool enabled=true){
            var r=Rect(label,p,new(.5f,.5f),at,size);var im=ImageOn(r,new(.13f,.20f,.22f,1),true);var rule=Rect("Button accent",r,new(0,.5f),new(2,0),new(3,size.y));ImageOn(rule,border);var btn=r.gameObject.AddComponent<Button>();btn.targetGraphic=im;var colors=btn.colors;colors.normalColor=Color.white;colors.highlightedColor=new(1,.83f,.52f,1);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new(.66f,.59f,.42f,1);colors.disabledColor=new(.40f,.40f,.40f,1);btn.colors=colors;btn.interactable=enabled;
            Label("Text",r,new(.5f,.5f),Vector2.zero,size-new Vector2(26,8),label,25,cream,TextAnchor.MiddleCenter,FontStyle.Bold);btn.onClick.AddListener(()=>action());return btn;
        }
        RectTransform Shade(){var r=Full("Dim background",root);ImageOn(r,new(0.025f,.045f,.055f,.64f),true);return r;}
        static string Relic(RelicId r)=>r switch {RelicId.PoseidonTrident=>"Трезубец Посейдона",RelicId.ZeusBracers=>"Наручи Зевса",RelicId.HermesSandals=>"Сандалии Гермеса",_=>"Ксифос"};
        static string Boon(BoonId b)=>b switch {BoonId.TidalStrike=>"Прилив",BoonId.ChainLightning=>"Цепная молния",BoonId.QuickStep=>"Шаг Гермеса",BoonId.DashWave=>"Бегущая волна",BoonId.Vitality=>"Дар жизни",BoonId.StrongerStrike=>"Сила Ареса",_=>"Быстрый клинок"};
        static string Explanation(BoonId b)=>b switch {BoonId.TidalStrike=>"Удар промачивает противника.",BoonId.ChainLightning=>"Удар вызывает молнию. По мокрым целям цепь длиннее.",BoonId.QuickStep=>"Рывок восстанавливается быстрее.",BoonId.DashWave=>"Рывок наносит урон и промачивает врагов.",BoonId.Vitality=>"+25 к пределу здоровья.",BoonId.StrongerStrike=>"+35% к урону оружия.",_=>"Меньше времени между ударами."};
                public void SetFade(float alpha){
            if(!canvas)return;
            if(!screenFade){var r=Full("Screen fade",canvas.transform);screenFade=ImageOn(r,Color.black,true);}
            screenFade.transform.SetAsLastSibling();screenFade.color=new(0,0,0,Mathf.Clamp01(alpha));screenFade.gameObject.SetActive(alpha>.001f);
        }
        public void Rebuild(bool menu,bool paused,bool loading){
            if(!canvas)return;
            if(root){root.gameObject.SetActive(false);Destroy(root.gameObject);}
            root=Full("Current interface",canvas.transform);
            currentMenu=menu;currentPaused=paused;hp=currency=phase=notice=dash=boons=bossLabel=power=null;healthFill=dashFill=bossFill=null;bossHealth=null;departurePanel=cityPanel=coastPanel=priestPanel=merchantPanel=bossPanel=routeSanctuaryPanel=routeChallengePanel=routeBossPanel=null;direction=null;
            if(menu){Title();return;}
            if(loading){return;}
            Hud();if(game.Run.Phase==RunPhase.Arrival)EntryPrompts();
            if(paused){Pause();return;}
            switch(game.Run.Phase){
                case RunPhase.Hub: if(game.SanctuaryDialog=="hub-priest")HubPriest();break;
                case RunPhase.Reward: Reward();break;
                case RunPhase.RouteChoice:if(game.OnMainland)OverlandRoutePrompts();else Route();break;
                case RunPhase.Sanctuary:if(game.SanctuaryDialog.Length>0)Sanctuary();else if(!game.LandTransit)SanctuaryPrompts();break;
                case RunPhase.Won:Result(true);break;
                case RunPhase.Lost:Result(false);break;
            }
        }
        void Title(){
            var veil=Full("Title atmosphere",root);ImageOn(veil,new(.05f,.08f,.10f,.22f),true);
            var menu=Rect("Title panel",root,new(0,.5f),new(343,0),new(686,890));ImageOn(menu,new(.037f,.065f,.080f,.94f),true);Canvas.ForceUpdateCanvases();float titleScale=Mathf.Min(1,root.rect.height/900f);menu.localScale=Vector3.one*titleScale;menu.anchoredPosition=new Vector2(343*titleScale,0);
            Ornament(menu,new(.5f,1),new(0,-29),new(568,21));
            Label("Title SIGILLA",menu,new(.5f,1),new(0,-112),new(620,110),"SIGILLA",82,cream,TextAnchor.MiddleCenter);
            Label("Title TARTARI",menu,new(.5f,1),new(0,-201),new(620,106),"TARTARI",82,cream,TextAnchor.MiddleCenter);
            Label("Subtitle",menu,new(.5f,1),new(0,-283),new(590,45),"ПЕЧАТИ ТАРТАРА",30,border,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Premise",menu,new(.5f,1),new(0,-365),new(530,115),"Врата Тартара расколоты. Аид вернул тебя к жизни, чтобы ты восстановил печати и остановил чудовищ.",24,cream);
            ButtonAt(menu,"ВОССТАТЬ",new(0,-25),new(445,66),game.BeginGame);
            ButtonAt(menu,"Настройки",new(0,-106),new(445,59),TitleSettings);
            ButtonAt(menu,"Выход",new(0,-181),new(445,55),game.ExitGame);
            Label("Controls",menu,new(.5f,0),new(0,142),new(580,97),"WASD - движение   •   ЛКМ / ПКМ - удары\nSpace - рывок   •   E - взаимодействие",22,soft);
            Ornament(menu,new(.5f,0),new(0,54),new(568,20));
            Label("Version",menu,new(.5f,0),new(0,20),new(580,34),"Первый поход • Одиночная игра",18,border);
        }
        void SliderAt(Transform p,string label,float y,string pref,float initial,Action<float> apply){
            Label(label,p,new(.5f,.5f),new(-155,y+28),new(230,33),label,23,cream,TextAnchor.MiddleLeft);
            float value=PlayerPrefs.GetFloat(pref,initial);
            var r=Rect(label+" slider",p,new(.5f,.5f),new(0,y),new(420,26));ImageOn(r,new(.14f,.22f,.24f,1),true);
            var fill=Rect("Fill",r,new(.5f,.5f),Vector2.zero,new(400,18));ImageOn(fill,new(.50f,.59f,.42f,1));
            var h=Rect("Handle",r,new(.5f,.5f),Vector2.zero,new(23,30));ImageOn(h,border,true);
            var s=r.gameObject.AddComponent<Slider>();s.fillRect=fill;s.handleRect=h;s.targetGraphic=h.GetComponent<Image>();s.minValue=0;s.maxValue=1;s.value=value;s.onValueChanged.AddListener(v=>{PlayerPrefs.SetFloat(pref,v);apply(v);});
        }
        void TitleSettings(){
            var bg=Shade();var p=Panel("Title settings",bg,new(610,520));Label("Title",p,new(.5f,1),new(0,-58),new(560,70),"Настройки звука",43,cream);
            SliderAt(p,"Общая громкость",91,"Sigilla.Volume",.65f,game.SetVolume);
            SliderAt(p,"Музыка",7,"Sigilla.Music",.78f,game.SetMusicVolume);
            SliderAt(p,"Эффекты", -77,"Sigilla.Effects",.86f,game.SetEffectsVolume);
            ButtonAt(p,"Назад",new(0,-180),new(280,54),()=>Destroy(bg.gameObject));
        }
        void Hud(){
            var left=Rect("Health panel",root,new(0,1),new(227,-63),new(420,100));ImageOn(left,dark);
            Label("Health label",left,new(.5f,1),new(0,-17),new(380,30),"ЖИЗНЬ",18,border,TextAnchor.MiddleLeft,FontStyle.Bold);
            var bg=Rect("Health background",left,new(.5f,.5f),new(0,-6),new(380,25));ImageOn(bg,new(.15f,.12f,.13f,1));
            healthFill=ImageOn(Rect("Health fill",bg,new(.5f,.5f),Vector2.zero,new(380,25)),new(.66f,.20f,.18f,1));healthFill.type=Image.Type.Simple;
            hp=Label("Health number",bg,new(.5f,.5f),Vector2.zero,new(360,25),"",18,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            var dashBg=Rect("Dash background",left,new(.5f,.5f),new(0,-34),new(380,10));ImageOn(dashBg,new(.16f,.18f,.18f,1));
            dashFill=ImageOn(Rect("Dash fill",dashBg,new(.5f,.5f),Vector2.zero,new(380,10)),new(.40f,.69f,.70f,1));dashFill.type=Image.Type.Filled;dashFill.fillMethod=Image.FillMethod.Horizontal;
            power=Label("Power cooldown",root,new(0,1),new(228,-132),new(416,31),"",20,border,TextAnchor.MiddleLeft,FontStyle.Bold);
            phase=Label("Phase",root,new(.5f,1),new(0,-42),new(490,44),"",29,cream,TextAnchor.MiddleCenter,FontStyle.Bold);var boss=Rect("Boss health",root,new(.5f,1),new(0,-93),new(620,55));bossHealth=boss.gameObject;ImageOn(boss,dark);bossLabel=Label("Boss name",boss,new(.5f,1),new(0,-14),new(580,27),"ЦИКЛОП",21,border,TextAnchor.MiddleCenter,FontStyle.Bold);var bar=Rect("Boss health track",boss,new(.5f,0),new(0,13),new(580,16));ImageOn(bar,new(.18f,.12f,.15f,1));bossFill=ImageOn(Rect("Boss fill",bar,new(.5f,.5f),Vector2.zero,new(580,16)),new(.64f,.19f,.17f,1));bossHealth.SetActive(false);
            currency=Label("Currency",root,new(1,1),new(-198,-43),new(365,57),"",23,cream,TextAnchor.MiddleRight,FontStyle.Bold);
            notice=Label("Notification",root,new(.5f,.82f),Vector2.zero,new(920,50),"",26,cream,TextAnchor.MiddleCenter,FontStyle.Bold);direction=Label("Travel direction",root,new(.5f,1),new(0,-95),new(56,56),"↑",42,border,TextAnchor.MiddleCenter,FontStyle.Bold);
            boons=Label("Boons",root,new(0,0),new(250,46),new(460,72),"",19,cream,TextAnchor.MiddleLeft);
            dash=Label("Controls",root,new(1,0),new(-256,35),new(480,50),"",18,cream,TextAnchor.MiddleRight);
            if(game.Run.Phase==RunPhase.Hub){
                ButtonAt(root,"Реликвии храма",new(0,-362),new(230,49),Temple);
                var panel=Rect("Departure",root,new(.5f,.23f),Vector2.zero,new(430,72));departurePanel=panel.gameObject;ImageOn(panel,dark,true);ButtonAt(panel,"E   Сесть в лодку",Vector2.zero,new(400,55),game.Depart);
                if(game.Run.Profile.priestRescued && game.SanctuaryDialog.Length==0){var pt=Rect("Rescued priest prompt",root,new(.5f,.23f),Vector2.zero,new(490,76));priestPanel=pt.gameObject;ImageOn(pt,dark,true);ButtonAt(pt,"E   Поговорить со жрецом",Vector2.zero,new(460,56),game.OpenHubPriestDialog);}
            }
        }
        void EntryPrompts(){
            var a=Rect("City entry",root,new(.5f,.23f),Vector2.zero,new(490,76));cityPanel=a.gameObject;ImageOn(a,dark,true);ButtonAt(a,"E   Разрушенный квартал",Vector2.zero,new(460,56),()=>game.EnterFirstRoute(EntryRouteId.CityRuins));
            var b=Rect("Rocky coast entry",root,new(.5f,.23f),Vector2.zero,new(490,76));coastPanel=b.gameObject;ImageOn(b,dark,true);ButtonAt(b,"E   Скалистый берег",Vector2.zero,new(460,56),()=>game.EnterFirstRoute(EntryRouteId.RockyCoast));
            Label("Arrival instruction",root,new(.5f,.1f),Vector2.zero,new(860,55),"Выбери дорогу: к руинам города или вдоль скал.",25,cream);
        }
        void Temple(){
            var bg=Shade();var p=Panel("Temple collection",bg,new(660,500));Label("Title",p,new(.5f,1),new(0,-52),new(620,54),"Реликвии храма",35,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Explanation",p,new(.5f,1),new(0,-105),new(610,44),"Перед походом можно взять только одну реликвию.",20,soft);
            int i=0;foreach(RelicId r in Enum.GetValues(typeof(RelicId))){var local=r;bool unlocked=game.Run.Profile.IsUnlocked(r);ButtonAt(p,(game.Run.SelectedRelic==r?"✓  ":"")+Relic(r)+(unlocked?"":"  🔒"),new(0,93-i*58),new(540,49),()=>game.SelectRelic(local),unlocked);i++;}
            
            ButtonAt(p,"Закрыть",new(0,-211),new(230,44),()=>Destroy(bg.gameObject));
        }
        void HubPriest(){
            var bg=Shade();var p=Panel("Haven priest",bg,new(720,455));var profile=game.Run.Profile;
            Label("Title",p,new(.5f,1),new(0,-50),new(680,70),"Жрец острова",42,cream);
            Label("Dialogue",p,new(.5f,.5f),new(0,39),new(620,112),"Ты вернул мне дом, странник. Угли Тартара в храме теперь могут укрепить твоё тело перед следующим походом.",26,cream);
            Label("Health",p,new(.5f,.5f),new(0,-47),new(620,44),"Начальное здоровье: "+profile.StartingHealth+"  •  Угли: "+profile.embers,23,border);
            ButtonAt(p,"Укрепить жизнь (+10)  •  3 угля",new(0,-103),new(595,58),game.UpgradeTemple,profile.embers>=3&&profile.templeLevel<5);
            ButtonAt(p,"Завершить разговор",new(0,-176),new(420,50),game.CloseSanctuaryDialog);
        }
        void Pause(){
            var bg=Shade();var p=Panel("Pause",bg,new(600,485));Label("Title",p,new(.5f,1),new(0,-52),new(520,60),"ПАУЗА",42,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            ButtonAt(p,"Продолжить",new(0,86),new(420,58),game.TogglePause);
            Label("Volume",p,new(.5f,.5f),new(0,6),new(420,34),"Громкость звука",23,cream);
            var r=Rect("Volume control",p,new(.5f,.5f),new(0,-34),new(400,30));ImageOn(r,new(.16f,.20f,.22f,1),true);var fill=Rect("Fill",r,new(.5f,.5f),Vector2.zero,new(380,20));ImageOn(fill,new(.43f,.65f,.61f,1));var h=Rect("Handle",r,new(.5f,.5f),Vector2.zero,new(26,30));ImageOn(h,border,true);var slider=r.gameObject.AddComponent<Slider>();slider.fillRect=fill;slider.handleRect=h;slider.targetGraphic=h.GetComponent<Image>();slider.minValue=0;slider.maxValue=1;slider.value=PlayerPrefs.GetFloat("Sigilla.Volume",.65f);slider.onValueChanged.AddListener(v=>{PlayerPrefs.SetFloat("Sigilla.Volume",v);game.SetVolume(v);});
            ButtonAt(p,"Выйти из игры",new(0,-109),new(420,57),game.ExitGame);
            Label("Hint",p,new(.5f,0),new(0,32),new(520,42),"Esc - вернуться к игре",19,soft);
        }
        void Reward(){
            var bg=Shade();var p=Panel("Divine reward",bg,new(1150,475));Label("Title",p,new(.5f,1),new(0,-46),new(1080,58),"Боги услышали тебя",38,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Sub",p,new(.5f,1),new(0,-93),new(1060,36),"Выбери одно благословение. Оно действует до конца похода.",22,soft);
            var choices=game.AvailableBoons().OrderBy(x=>((int)x+game.Run.ClearedEncounters*3)%7).Take(3).ToArray();
            for(int i=0;i<choices.Length;i++){var b=choices[i];var card=Rect("Boon "+b,p,new(.5f,.5f),new((i-1)*365,-36),new(340,270));ImageOn(card,new(.13f,.18f,.2f,1));Label("Name",card,new(.5f,1),new(0,-48),new(300,56),Boon(b),28,border,TextAnchor.MiddleCenter,FontStyle.Bold);Label("Description",card,new(.5f,.5f),new(0,8),new(296,106),Explanation(b),22,cream);ButtonAt(card,"Принять",new(0,-98),new(265,52),()=>game.ChooseBoon(b));}
        }
        void OverlandRoutePrompts(){
            GameObject Prompt(string name,string label,Action callback){var p=Rect(name,root,new(.5f,.23f),Vector2.zero,new(490,76));ImageOn(p,dark,true);ButtonAt(p,label,Vector2.zero,new(460,56),callback);return p.gameObject;}
            if(game.Run.Route==RouteId.Challenge)routeBossPanel=Prompt("Cave exit prompt","E   К храму циклопа",game.EnterBoss);
            else {routeSanctuaryPanel=Prompt("Grove road prompt","E   Священная роща",()=>game.ChooseRoute(RouteId.Sanctuary));routeChallengePanel=Prompt("Cavern road prompt","E   Пещера испытаний",()=>game.ChooseRoute(RouteId.Challenge));}
        }
        void Route(){
            var bg=Shade();var p=Panel("Routes",bg,new(860,430));Label("Title",p,new(.5f,1),new(0,-48),new(810,58),"Путь вперёд",38,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            if(game.Run.Route==RouteId.Challenge){Label("Boss",p,new(.5f,.5f),new(0,40),new(740,76),"Пустынный двор за воротами. Там слышится рёв.",25,cream);ButtonAt(p,"К циклопу",new(0,-84),new(410,62),game.EnterBoss);}
            else{Label("Safe",p,new(.5f,.5f),new(-220,42),new(380,100),"Святилище\nВосстанови здоровье, получи благословение или купи усиление.",23,cream);Label("Risk",p,new(.5f,.5f),new(220,42),new(380,100),"Испытание\nБольше чудовищ, больше оболов и шанс усилиться перед боссом.",23,cream);ButtonAt(p,"Святилище",new(-220,-95),new(365,60),()=>game.ChooseRoute(RouteId.Sanctuary));ButtonAt(p,"Испытание",new(220,-95),new(365,60),()=>game.ChooseRoute(RouteId.Challenge));}
        }
        void SanctuaryPrompts(){
            RectTransform Prompt(string n,string label,Action action){var a=Rect(n,root,new(.5f,.23f),Vector2.zero,new(490,76));ImageOn(a,dark,true);ButtonAt(a,label,Vector2.zero,new(460,56),action);return a;}
            priestPanel=Prompt("Priest prompt","E   Поговорить со жрецом",()=>game.OpenSanctuaryDialog("priest")).gameObject;
            merchantPanel=Prompt("Merchant prompt","E   Поговорить с торговцем",()=>game.OpenSanctuaryDialog("merchant")).gameObject;
            bossPanel=Prompt("Boss gate prompt","E   Выйти к святилищу циклопа",game.EnterBoss).gameObject;
            Label("Safe area",root,new(.5f,.1f),Vector2.zero,new(940,55),"Жрец и торговец помогут подготовиться к следующему бою.",22,cream);
        }
        void Sanctuary(){
            var bg=Shade();var p=Panel("Sanctuary",bg,new(970,535));bool priest=game.SanctuaryDialog=="priest";
            Label("Title",p,new(.5f,1),new(0,-43),new(900,58),priest?"Жрец священной рощи":"Торговец из приморского города",37,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            var b=game.AvailableBoons().ToArray();
            if(priest){
                Label("Dialogue",p,new(.5f,.5f),new(0,125),new(840,75),"Вестник Аида, прими мой дар. Пусть боги даруют тебе силы вернуть свет Элладе.",25,cream);
                if(b.Length>0){var first=b[0];Label("Blessing",p,new(.5f,.5f),new(0,48),new(840,58),Boon(first)+". "+Explanation(first),23,border);ButtonAt(p,game.CanBless?"Принять благословение":"Благословение получено",new(0,-27),new(600,60),()=>game.Bless(first),game.CanBless);}
            }else{
                Label("Dialogue",p,new(.5f,.5f),new(0,125),new(840,75),"Мои товары спаслись от огня Тартара. Возьми то, что пригодится в дороге.",25,cream);
                var market=b.Take(3).ToArray();for(int i=0;i<market.Length;i++){var m=market[i];ButtonAt(p,Boon(m)+" • 5 оболов",new(0,48-i*61),new(600,55),()=>game.Buy(m),game.Run.Obols>=5);}
                Label("Balance",p,new(.5f,.5f),new(0,-138),new(850,40),"Оболы: "+game.Run.Obols,22,border);
            }
            ButtonAt(p,"Продолжить путь",new(0,-208),new(400,55),game.CloseSanctuaryDialog);
        }
        void Result(bool won){
            var bg=Shade();var p=Panel("Run result",bg,new(760,445));Label("Title",p,new(.5f,1),new(0,-55),new(680,72),won?"ПЕЧАТЬ ВОССТАНОВЛЕНА":"АИД ВОЗВРАЩАЕТ ТЕБЯ",37,border,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Narrative",p,new(.5f,.5f),new(0,35),new(660,112),won?"Циклоп пал. Реликвия Посейдона найдена, а спасённый жрец ждёт тебя в храме.":"Ты пал, но за тобой всё ещё долг перед Аидом. Угли Тартара останутся с тобой.",24,cream);
            Label("Embers",p,new(.5f,.5f),new(0,-64),new(650,55),"Угли в храме: "+game.Run.Profile.embers,24,border);
            ButtonAt(p,"Вернуться на остров",new(0,-155),new(440,62),game.ReturnToHaven);
        }
        public void UpdateHud(){
            if(!hp||game.Health==null)return;var run=game.Run;hp.text=$"{Mathf.CeilToInt(game.Health.Health)} / {game.Health.MaxHealth:F0}";
            if(healthFill){float ratio=game.Health.Health/game.Health.MaxHealth;healthFill.rectTransform.sizeDelta=new(380*ratio,25);healthFill.rectTransform.anchoredPosition=new(-190*(1-ratio),0);}
            float f=game.Hero?1-Mathf.Clamp01(game.Hero.DashRemaining/CombatRules.DashCooldown(run)):1;
            if(dashFill){dashFill.fillAmount=1;dashFill.rectTransform.sizeDelta=new(380*f,10);dashFill.rectTransform.anchoredPosition=new(-190*(1-f),0);}
            currency.text="Оболы "+run.Obols+"    Угли "+run.Profile.embers;
            phase.text=run.Phase==RunPhase.Hub?"Остров возвращённых":run.Phase==RunPhase.Arrival?"Прибрежный город":run.Phase==RunPhase.Boss?"Циклоп":run.Phase==RunPhase.Encounter?"Волна "+game.Wave:"";
            var boss=game.Enemies.FirstOrDefault(e=>e&&e.type==CombatEnemy.Kind.Cyclops);if(bossHealth)bossHealth.SetActive(boss!=null&&run.Phase==RunPhase.Boss);if(boss){phase.text="Святилище Тартара";float fraction=boss.HP/boss.MaxHP;bossFill.rectTransform.sizeDelta=new(580*fraction,16);bossFill.rectTransform.anchoredPosition=new(-290*(1-fraction),0);bossLabel.text="ЦИКЛОП   "+Mathf.CeilToInt(boss.HP)+" / "+Mathf.CeilToInt(boss.MaxHP);}
            notice.text=game.SaveError.Length>0?game.SaveError:game.Notice.Length>0?game.Notice:game.LandObjective;
            if(game.LandTransit)phase.text="Путь по Элладе";if(direction){var target=game.ObjectiveMarker;direction.gameObject.SetActive(target&&game.Hero);if(target&&game.Hero&&Camera.main){var a=Camera.main.WorldToScreenPoint(game.Hero.transform.position);var b=Camera.main.WorldToScreenPoint(target.position);var d=b-a;direction.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(-d.x,d.y)*Mathf.Rad2Deg);}}
            boons.text="Снаряжение: "+Relic(run.Phase==RunPhase.Hub?run.SelectedRelic:run.StartingRelic)+"\n"+string.Join(" • ",run.Boons.Select(Boon));
            dash.text="WASD  •  ЛКМ удар  •  ПКМ особый удар  •  Space рывок";
            if(power)power.text=run.IsCombat?(run.StartingRelic==RelicId.PoseidonTrident?"Волна Посейдона":"Круговой удар")+(game.PowerRemaining>0?"  "+game.PowerRemaining.ToString("0.0")+" с":"  ГОТОВ"):"";
            if(departurePanel)departurePanel.SetActive(game.AtDeparture&&!currentMenu&&!currentPaused);if(cityPanel)cityPanel.SetActive(game.AtCityGate&&!currentPaused);if(coastPanel)coastPanel.SetActive(game.AtCoastGate&&!currentPaused);if(priestPanel)priestPanel.SetActive(game.AtPriest&&!currentPaused);if(merchantPanel)merchantPanel.SetActive(game.AtMerchant&&!currentPaused);if(bossPanel)bossPanel.SetActive(game.AtBossGate&&!currentPaused);if(routeSanctuaryPanel)routeSanctuaryPanel.SetActive(game.AtSanctuaryRoute&&!currentPaused);if(routeChallengePanel)routeChallengePanel.SetActive(game.AtChallengeRoute&&!currentPaused);if(routeBossPanel)routeBossPanel.SetActive(game.AtBossGate&&!currentPaused);
        }
    }
}




