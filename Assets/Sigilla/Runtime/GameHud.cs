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
        Font font;
        Text hp,currency,phase,notice,dash,boons;
        Image healthFill,dashFill;
        GameObject departurePanel;
        bool currentMenu,currentPaused;
        readonly Color dark=new(.08f,.106f,.13f,.94f),border=new(.66f,.50f,.29f,1),cream=new(.98f,.91f,.76f,1), soft=new(.72f,.72f,.65f,1);
        public void Setup(GameFlow g){
            game=g;font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            var rt=Rect(n,p,anchor,pos,size);var tx=rt.gameObject.AddComponent<Text>();tx.font=font;tx.fontSize=pt;tx.fontStyle=style;tx.color=c;tx.alignment=align;tx.text=value;tx.horizontalOverflow=HorizontalWrapMode.Wrap;tx.verticalOverflow=VerticalWrapMode.Truncate;tx.raycastTarget=false;return tx;
        }
        RectTransform Panel(string n,Transform p,Vector2 size,Vector2 pos=default){
            var rt=Rect(n,p,new(.5f,.5f),pos,size);ImageOn(rt,dark,true);var rim=Rect("Gold upper rule",rt,new(.5f,1),new(0,-2),new(size.x,4));ImageOn(rim,border);return rt;
        }
        Button ButtonAt(Transform p,string label,Vector2 at,Vector2 size,Action action,bool enabled=true){
            var r=Rect(label,p,new(.5f,.5f),at,size);var im=ImageOn(r,new(.16f,.21f,.23f,1),true);var btn=r.gameObject.AddComponent<Button>();btn.targetGraphic=im;var colors=btn.colors;colors.normalColor=Color.white;colors.highlightedColor=new(1,.83f,.52f,1);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new(.66f,.59f,.42f,1);colors.disabledColor=new(.40f,.40f,.40f,1);btn.colors=colors;btn.interactable=enabled;
            Label("Text",r,new(.5f,.5f),Vector2.zero,size-new Vector2(26,8),label,25,cream,TextAnchor.MiddleCenter,FontStyle.Bold);btn.onClick.AddListener(()=>action());return btn;
        }
        RectTransform Shade(){var r=Full("Dim background",root);ImageOn(r,new(0.025f,.045f,.055f,.64f),true);return r;}
        static string Relic(RelicId r)=>r switch {RelicId.PoseidonTrident=>"Трезубец Посейдона",RelicId.ZeusBracers=>"Наручи Зевса",RelicId.HermesSandals=>"Сандалии Гермеса",_=>"Ксифос"};
        static string Boon(BoonId b)=>b switch {BoonId.TidalStrike=>"Прилив",BoonId.ChainLightning=>"Цепная молния",BoonId.QuickStep=>"Шаг Гермеса",BoonId.DashWave=>"Бегущая волна",BoonId.Vitality=>"Дар жизни",BoonId.StrongerStrike=>"Сила Ареса",_=>"Быстрый клинок"};
        static string Explanation(BoonId b)=>b switch {BoonId.TidalStrike=>"Удар промачивает противника.",BoonId.ChainLightning=>"Удар вызывает молнию. По мокрым целям цепь длиннее.",BoonId.QuickStep=>"Рывок восстанавливается быстрее.",BoonId.DashWave=>"Рывок наносит урон и промачивает врагов.",BoonId.Vitality=>"+25 к пределу здоровья.",BoonId.StrongerStrike=>"+35% к урону оружия.",_=>"Меньше времени между ударами."};
        public void Rebuild(bool menu,bool paused,bool loading){
            if(!canvas)return;
            if(root){root.gameObject.SetActive(false);Destroy(root.gameObject);}
            root=Full("Current interface",canvas.transform);
            currentMenu=menu;currentPaused=paused;hp=currency=phase=notice=dash=boons=null;healthFill=dashFill=null;departurePanel=null;
            if(menu){Title();return;}
            if(loading){var bg=Shade();var p=Panel("Journey",bg,new(540,180));Label("Loading",p,new(.5f,.5f),Vector2.zero,new(480,70),"Переправа через Эгейское море…",27,cream);return;}
            Hud();
            if(paused){Pause();return;}
            switch(game.Run.Phase){
                case RunPhase.Reward: Reward();break;
                case RunPhase.RouteChoice:Route();break;
                case RunPhase.Sanctuary:Sanctuary();break;
                case RunPhase.Won:Result(true);break;
                case RunPhase.Lost:Result(false);break;
            }
        }
        void Title(){
            var veil=Full("Title atmosphere",root);ImageOn(veil,new(.05f,.08f,.10f,.45f),true);
            Label("Title",root,new(.5f,.76f),Vector2.zero,new(1120,120),"SIGILLA TARTARI",78,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Subtitle",root,new(.5f,.68f),Vector2.zero,new(1050,50),"ПЕЧАТИ ТАРТАРА",27,border,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Premise",root,new(.5f,.56f),Vector2.zero,new(880,92),"Врата Тартара расколоты. Аид вернул тебя к жизни, чтобы ты восстановил печати и остановил чудовищ.",24,cream);
            ButtonAt(root,"ВОССТАТЬ",new(0,-52),new(350,65),game.BeginGame);
            ButtonAt(root,"Выход",new(0,-133),new(350,55),game.ExitGame);
            Label("Controls",root,new(.5f,.12f),Vector2.zero,new(1150,55),"WASD - движение     ЛКМ - удар     Space - рывок     E - взаимодействие     Esc - пауза",21,cream);
            Label("Build",root,new(.5f,.05f),Vector2.zero,new(700,32),"Первый поход • Одиночная игра",17,soft);
        }
        void Hud(){
            var left=Rect("Health panel",root,new(0,1),new(227,-63),new(420,100));ImageOn(left,dark);
            Label("Health label",left,new(.5f,1),new(0,-17),new(380,30),"ЖИЗНЬ",18,border,TextAnchor.MiddleLeft,FontStyle.Bold);
            var bg=Rect("Health background",left,new(.5f,.5f),new(0,-6),new(380,25));ImageOn(bg,new(.15f,.12f,.13f,1));
            healthFill=ImageOn(Rect("Health fill",bg,new(.5f,.5f),Vector2.zero,new(380,25)),new(.66f,.20f,.18f,1));healthFill.type=Image.Type.Filled;healthFill.fillMethod=Image.FillMethod.Horizontal;
            hp=Label("Health number",bg,new(.5f,.5f),Vector2.zero,new(360,25),"",18,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            var dashBg=Rect("Dash background",left,new(.5f,.5f),new(0,-34),new(380,10));ImageOn(dashBg,new(.16f,.18f,.18f,1));
            dashFill=ImageOn(Rect("Dash fill",dashBg,new(.5f,.5f),Vector2.zero,new(380,10)),new(.40f,.69f,.70f,1));dashFill.type=Image.Type.Filled;dashFill.fillMethod=Image.FillMethod.Horizontal;
            phase=Label("Phase",root,new(.5f,1),new(0,-42),new(490,44),"",27,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            currency=Label("Currency",root,new(1,1),new(-198,-43),new(365,57),"",23,cream,TextAnchor.MiddleRight,FontStyle.Bold);
            notice=Label("Notification",root,new(.5f,.82f),Vector2.zero,new(920,50),"",26,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            boons=Label("Boons",root,new(0,0),new(250,46),new(460,72),"",19,cream,TextAnchor.MiddleLeft);
            dash=Label("Controls",root,new(1,0),new(-256,35),new(480,50),"",18,cream,TextAnchor.MiddleRight);
            if(game.Run.Phase==RunPhase.Hub){
                ButtonAt(root,"Реликвии храма",new(0,-362),new(230,49),Temple);
                var panel=Rect("Departure",root,new(.5f,.23f),Vector2.zero,new(430,72));departurePanel=panel.gameObject;ImageOn(panel,dark,true);ButtonAt(panel,"E   Отправиться в поход",Vector2.zero,new(400,55),game.Depart);
            }
        }
        void Temple(){
            var bg=Shade();var p=Panel("Temple collection",bg,new(660,500));Label("Title",p,new(.5f,1),new(0,-52),new(620,54),"Реликвии храма",35,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Explanation",p,new(.5f,1),new(0,-105),new(610,44),"Перед походом можно взять только одну реликвию.",20,soft);
            int i=0;foreach(RelicId r in Enum.GetValues(typeof(RelicId))){var local=r;bool unlocked=game.Run.Profile.IsUnlocked(r);ButtonAt(p,(game.Run.SelectedRelic==r?"✓  ":"")+Relic(r)+(unlocked?"":"  🔒"),new(0,93-i*58),new(540,49),()=>game.SelectRelic(local),unlocked);i++;}
            ButtonAt(p,"Укрепить храм • 3 угля",new(0,-151),new(540,49),game.UpgradeTemple,game.Run.Profile.embers>=3&&game.Run.Profile.templeLevel<5);
            ButtonAt(p,"Закрыть",new(0,-211),new(230,44),()=>Destroy(bg.gameObject));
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
        void Route(){
            var bg=Shade();var p=Panel("Routes",bg,new(860,430));Label("Title",p,new(.5f,1),new(0,-48),new(810,58),"Путь вперёд",38,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            if(game.Run.Route==RouteId.Challenge){Label("Boss",p,new(.5f,.5f),new(0,40),new(740,76),"Пустынный двор за воротами. Там слышится рёв.",25,cream);ButtonAt(p,"К циклопу",new(0,-84),new(410,62),game.EnterBoss);}
            else{Label("Safe",p,new(.5f,.5f),new(-220,42),new(380,100),"Святилище\nВосстанови здоровье, получи благословение или купи усиление.",23,cream);Label("Risk",p,new(.5f,.5f),new(220,42),new(380,100),"Испытание\nБольше чудовищ, больше оболов и шанс усилиться перед боссом.",23,cream);ButtonAt(p,"Святилище",new(-220,-95),new(365,60),()=>game.ChooseRoute(RouteId.Sanctuary));ButtonAt(p,"Испытание",new(220,-95),new(365,60),()=>game.ChooseRoute(RouteId.Challenge));}
        }
        void Sanctuary(){
            var bg=Shade();var p=Panel("Sanctuary",bg,new(970,535));Label("Title",p,new(.5f,1),new(0,-43),new(900,58),"Передышка в святилище",37,cream,TextAnchor.MiddleCenter,FontStyle.Bold);
            var b=game.AvailableBoons().ToArray();if(b.Length>0){var first=b[0];Label("Priest",p,new(.5f,.5f),new(0,124),new(840,52),"Жрец предлагает "+Boon(first)+". "+Explanation(first),23,cream);ButtonAt(p,game.CanBless?"Принять благословение":"Благословение получено",new(0,68),new(600,55),()=>game.Bless(first),game.CanBless);}
            var market=b.Skip(1).Take(2).ToArray();for(int i=0;i<market.Length;i++){var m=market[i];ButtonAt(p,Boon(m)+" • 5 оболов",new((i-.5f)*410,-33),new(390,55),()=>game.Buy(m),game.Run.Obols>=5);}
            Label("Balance",p,new(.5f,.5f),new(0,-91),new(850,40),"Оболы: "+game.Run.Obols,22,border);
            ButtonAt(p,"Выйти к циклопу",new(0,-188),new(430,62),game.EnterBoss);
        }
        void Result(bool won){
            var bg=Shade();var p=Panel("Run result",bg,new(760,445));Label("Title",p,new(.5f,1),new(0,-55),new(680,72),won?"ПЕЧАТЬ ВОССТАНОВЛЕНА":"АИД ВОЗВРАЩАЕТ ТЕБЯ",37,border,TextAnchor.MiddleCenter,FontStyle.Bold);
            Label("Narrative",p,new(.5f,.5f),new(0,35),new(660,112),won?"Циклоп пал. Реликвия Посейдона найдена, а спасённый жрец ждёт тебя в храме.":"Ты пал, но за тобой всё ещё долг перед Аидом. Угли Тартара останутся с тобой.",24,cream);
            Label("Embers",p,new(.5f,.5f),new(0,-64),new(650,55),"Угли в храме: "+game.Run.Profile.embers,24,border);
            ButtonAt(p,"Вернуться на остров",new(0,-155),new(440,62),game.ReturnToHaven);
        }
        public void UpdateHud(){
            if(!hp||game.Health==null)return;var run=game.Run;hp.text=$"{Mathf.CeilToInt(game.Health.Health)} / {game.Health.MaxHealth:F0}";
            if(healthFill){healthFill.fillAmount=game.Health.Health/game.Health.MaxHealth;healthFill.rectTransform.sizeDelta=new(380*healthFill.fillAmount,25);healthFill.rectTransform.anchoredPosition=new(-190*(1-healthFill.fillAmount),0);}
            float f=game.Hero?1-Mathf.Clamp01(game.Hero.DashRemaining/CombatRules.DashCooldown(run)):1;
            if(dashFill){dashFill.fillAmount=1;dashFill.rectTransform.sizeDelta=new(380*f,10);dashFill.rectTransform.anchoredPosition=new(-190*(1-f),0);}
            currency.text="Оболы "+run.Obols+"    Угли "+run.Profile.embers;
            phase.text=run.Phase==RunPhase.Hub?"Остров возвращённых":run.Phase==RunPhase.Boss?"Циклоп":run.Phase==RunPhase.Encounter?"Волна "+game.Wave:"";
            var boss=game.Enemies.FirstOrDefault(e=>e&&e.type==CombatEnemy.Kind.Cyclops);if(boss)phase.text="Циклоп   "+Mathf.CeilToInt(boss.HP)+" / "+Mathf.CeilToInt(boss.MaxHP);
            notice.text=game.SaveError.Length>0?game.SaveError:game.Notice;
            boons.text="Снаряжение: "+Relic(run.Phase==RunPhase.Hub?run.SelectedRelic:run.StartingRelic)+"\n"+string.Join(" • ",run.Boons.Select(Boon));
            dash.text="WASD  •  ЛКМ удар  •  Space рывок  •  Esc";
            if(departurePanel)departurePanel.SetActive(game.AtDeparture&&!currentMenu&&!currentPaused);
        }
    }
}
