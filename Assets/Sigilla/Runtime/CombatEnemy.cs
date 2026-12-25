using System.Collections.Generic;
using UnityEngine;
namespace Sigilla
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class CombatEnemy : MonoBehaviour
    {
        public enum Kind { Soldier, Shade, Cyclops }
        public Kind type;
        public float MaxHP {get;private set;}
        public float HP {get;private set;}
        public float WetSeconds {get;private set;}
        public bool IsDead => HP<=0;
        GameFlow game;
        CharacterController cc;
        Transform art;
        float attackTimer, windup, attackRadius, hurtFlash;
        float gravity;
        Vector3 attackTarget;
        GameObject ring;
        Renderer[] renderers;
        readonly List<Color[]> baseColors=new(); CharacterMotion motion;Color lastTint=Color.clear;
        public void Setup(GameFlow owner,Kind kind,float difficulty){
            game=owner;type=kind;cc=GetComponent<CharacterController>();art=transform.Find("Art");
            MaxHP=kind==Kind.Cyclops?310:kind==Kind.Shade?36:54;MaxHP*=difficulty;HP=MaxHP;
            cc.height=kind==Kind.Cyclops?3.9f:1.9f;cc.radius=kind==Kind.Cyclops?.72f:.29f;cc.center=Vector3.up*cc.height*.5f;cc.skinWidth=.045f;cc.stepOffset=.32f;cc.slopeLimit=50;
            motion=GetComponentInChildren<CharacterMotion>();renderers=GetComponentsInChildren<Renderer>();foreach(var rr in renderers){var colors=new Color[rr.sharedMaterials.Length];for(int i=0;i<colors.Length;i++){var mat=rr.sharedMaterials[i];colors[i]=mat?(mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor"):mat.HasProperty("_Color")?mat.GetColor("_Color"):Color.white):Color.white;}baseColors.Add(colors);}
            attackTimer=Random.Range(.4f,1.3f);
        }
        public void Wet(float duration){WetSeconds=Mathf.Max(WetSeconds,duration);}
        public void Hit(float dmg,Vector3 from){
            if(IsDead)return;HP=Mathf.Max(0,HP-dmg);hurtFlash=.12f;
            if(IsDead){if(ring)Destroy(ring);game.EnemyDied(this);if(motion){motion.Die();cc.enabled=false;Destroy(gameObject,.72f);}else Destroy(gameObject);}
            else if(type!=Kind.Cyclops){var n=(transform.position-from);n.y=0;cc.Move(n.normalized*.24f);}
        }
        void Update(){
            if(!game||IsDead||!game.CombatRunning||!game.Hero)return;
            var dt=Time.deltaTime;WetSeconds=Mathf.Max(0,WetSeconds-dt);attackTimer-=dt;
            var here=transform.position;var delta=game.Hero.transform.position-here;delta.y=0;float distance=delta.magnitude;
            if(cc.isGrounded&&gravity<0)gravity=-1.5f;else gravity-=22*dt;cc.Move(Vector3.up*gravity*dt);
            if(art){if(distance>.1f&&windup<=0)art.rotation=Quaternion.Slerp(art.rotation,Quaternion.LookRotation(delta.normalized,Vector3.up),dt*8);}
            if(windup>0){motion?.Move(false);
                windup-=dt;
                if(ring){float f=1-Mathf.Clamp01(windup/(type==Kind.Cyclops?.85f:.58f));ring.transform.localScale=Vector3.one*(.72f+.28f*f);}
                if(windup<=0){
                    if(ring)Destroy(ring);game.Sfx("enemy");
                    if(type==Kind.Shade)game.SpawnBolt(here+Vector3.up*.9f,attackTarget,10);
                    else game.MonsterStrike(attackTarget,attackRadius,type==Kind.Cyclops?(HP<MaxHP*.45f?29:22):13);
                    attackTimer=type==Kind.Cyclops?(HP<MaxHP*.45f?1.05f:1.65f):type==Kind.Shade?2.25f:1.38f;
                }
            }else{
                float range=type==Kind.Shade?6.2f:type==Kind.Cyclops?3.4f:1.50f;
                if(distance<range&&attackTimer<=0){attackRadius=type==Kind.Cyclops?2.45f:type==Kind.Shade?.8f:1.18f;attackTarget=game.Hero.transform.position;windup=type==Kind.Cyclops?.85f:.58f;
                    ring=game.Telegraph(attackTarget,attackRadius,Palette.Danger);motion?.Attack();motion?.Move(false);
                }else if(distance>range*.79f){
                    float velocity=type==Kind.Cyclops?(HP<MaxHP*.45f?3.6f:2.55f):type==Kind.Shade?2.5f:3.1f;
                    Vector3 steer=delta.normalized;foreach(var e in game.Enemies){if(e==this||!e)continue;var off=here-e.transform.position;off.y=0;float d=off.magnitude;if(d>.001f&&d<1.17f)steer+=off.normalized*(1.17f-d)*.75f;}
                    cc.Move(Vector3.ClampMagnitude(steer,1)*velocity*dt);motion?.Move(true);
                    if(art&&!motion){var p=art.localPosition;p.y=Mathf.Sin(Time.time*11+GetInstanceID())*.035f;art.localPosition=p;}
                }
            }
            if(hurtFlash>0)hurtFlash-=dt;
            var tint=hurtFlash>0?Color.Lerp(Color.white,Palette.Danger,.22f):WetSeconds>0?Palette.Wet:Color.clear;
            if(tint!=lastTint){
                lastTint=tint;
                for(int i=0;i<renderers.Length;i++){
                    if(!renderers[i])continue;
                    for(int j=0;j<baseColors[i].Length;j++){var prop=new MaterialPropertyBlock();renderers[i].GetPropertyBlock(prop,j);prop.SetColor("_BaseColor",tint==Color.clear?baseColors[i][j]:Color.Lerp(baseColors[i][j],tint,.62f));renderers[i].SetPropertyBlock(prop,j);}
                }
            }
        }
        void OnDestroy(){if(ring)Destroy(ring);}
    }
}


