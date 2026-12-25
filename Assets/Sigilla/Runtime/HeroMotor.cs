using UnityEngine;
using UnityEngine.InputSystem;
namespace Sigilla
{
    // One world-space controller for the hub and all combat rooms.
    [RequireComponent(typeof(CharacterController))]
    public sealed class HeroMotor : MonoBehaviour
    {
        public float speed = 5.2f;
        public float dashSpeed = 16f;
        public float dashDuration = .17f;
        public float dashCooldown = 1.45f;public float attackCooldown=.48f;
        public bool AcceptInput = true;
        public bool IsDashing => dashTime > 0;
        public float DashRemaining => Mathf.Max(0, nextDash - Time.time);
        public Vector3 Facing => facing;
        public System.Action<Vector3> Dashed;
        public System.Action<Vector3> Attacked,PowerAttacked;
        CharacterController controller;
        Transform art;
        Vector3 facing = Vector3.forward, dashDir, spawnPosition;
        float dashTime, nextDash, verticalVelocity, swingTime, walkTime,nextMelee,pendingStrike=-1;bool pendingPower;Vector3 strikeDirection;
        Camera view;
        Quaternion artBaseRotation;CharacterMotion motion;float stepTravel;
        void Awake()
        {
            controller=GetComponent<CharacterController>(); view=Camera.main; spawnPosition=transform.position;
            art=transform.Find("Returned hero");
            if(art){artBaseRotation=art.localRotation;art.localRotation=Quaternion.identity;motion=art.GetComponentInChildren<CharacterMotion>();}
            controller.height=1.86f;controller.radius=.30f;controller.center=new(0,.94f,0);controller.stepOffset=.42f;controller.slopeLimit=50;controller.skinWidth=.045f;controller.minMoveDistance=0;
        }
        public void SetSpawn(Vector3 p){spawnPosition=p;Warp(p);}
        public void SetCheckpoint(Vector3 p){spawnPosition=p;}
        public void Warp(Vector3 p){controller.enabled=false;transform.position=p;controller.enabled=true;verticalVelocity=0;dashTime=0;pendingStrike=-1;pendingPower=false;}
        Vector3 LocalToWorld(Vector2 move) {
            if(!view)view=Camera.main;
            if(!view)return new Vector3(move.x,0,move.y);
            var f=view.transform.forward;f.y=0;f.Normalize();var r=view.transform.right;r.y=0;r.Normalize();
            return Vector3.ClampMagnitude(f*move.y+r*move.x,1);
        }
        Vector3 MouseDirection(){
            if(!view || Mouse.current==null)return facing;
            Ray r=view.ScreenPointToRay(Mouse.current.position.ReadValue());var plane=new Plane(Vector3.up,transform.position);
            if(plane.Raycast(r,out float d)){var aim=r.GetPoint(d)-transform.position;aim.y=0;if(aim.sqrMagnitude>.002f)return aim.normalized;}
            return facing;
        }
        void Update(){
            var key=Keyboard.current;Vector2 input=Vector2.zero;
            if(key!=null&&AcceptInput){input.x=(key.dKey.isPressed||key.rightArrowKey.isPressed?1:0)-(key.aKey.isPressed||key.leftArrowKey.isPressed?1:0);input.y=(key.wKey.isPressed||key.upArrowKey.isPressed?1:0)-(key.sKey.isPressed||key.downArrowKey.isPressed?1:0);}
            var movement=LocalToWorld(input);
            if(movement.sqrMagnitude>.02f&&!IsDashing&&pendingStrike<0)facing=movement.normalized;
            if(AcceptInput&&key!=null&&key.spaceKey.wasPressedThisFrame&&Time.time>=nextDash){
                dashDir=movement.sqrMagnitude>.02f?movement.normalized:facing;dashTime=dashDuration;nextDash=Time.time+dashCooldown;pendingStrike=-1;pendingPower=false;motion?.Dash();Dashed?.Invoke(dashDir);
            }
            if(AcceptInput&&!IsDashing&&pendingStrike<0&&Time.time>=nextMelee&&GameFlow.Instance&&GameFlow.Instance.CombatRunning&&GameFlow.Instance.PowerRemaining<=0&&((Mouse.current!=null&&Mouse.current.rightButton.wasPressedThisFrame)||(key!=null&&key.qKey.wasPressedThisFrame))){facing=MouseDirection();strikeDirection=facing;nextMelee=Time.time+.45f;pendingStrike=Time.time+.20f;pendingPower=true;motion?.Attack();}
            else if(AcceptInput&&Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame&&!IsDashing&&pendingStrike<0&&Time.time>=nextMelee){
                facing=MouseDirection();strikeDirection=facing;nextMelee=Time.time+attackCooldown;pendingStrike=Time.time+.13f;pendingPower=false;motion?.Attack();swingTime=.23f;
            }
            if(pendingStrike>=0&&Time.time>=pendingStrike){if(AcceptInput&&!IsDashing){if(pendingPower)PowerAttacked?.Invoke(strikeDirection);else Attacked?.Invoke(strikeDirection);}pendingStrike=-1;pendingPower=false;}if(controller.isGrounded&&verticalVelocity<0)verticalVelocity=-2;else verticalVelocity-=22*Time.deltaTime;
            if(IsDashing){movement=dashDir*dashSpeed;dashTime-=Time.deltaTime;}else movement*=speed;
            var horizontal=movement*Time.deltaTime;var game=GameFlow.Instance;if(game&&horizontal.sqrMagnitude>.000001f){var p=transform.position;if(!game.CanMoveOnLand(p,p+horizontal)){var x=new Vector3(horizontal.x,0,0);var z=new Vector3(0,0,horizontal.z);horizontal=game.CanMoveOnLand(p,p+x)?x:game.CanMoveOnLand(p,p+z)?z:Vector3.zero;}}
            controller.Move(horizontal+Vector3.up*verticalVelocity*Time.deltaTime);
            if(transform.position.y < -3)Warp(spawnPosition);
            if(art){
                var actual=controller.velocity;actual.y=0;bool moving=actual.sqrMagnitude>.12f&&!IsDashing;motion?.Move(moving);if(moving&&AcceptInput){stepTravel+=actual.magnitude*Time.deltaTime;if(stepTravel>=1.55f){stepTravel-=1.55f;GameFlow.Instance?.Sfx("step");}}else stepTravel=0;Quaternion target=Quaternion.LookRotation(facing,Vector3.up);
                art.rotation=Quaternion.Slerp(art.rotation,target,Time.deltaTime*14);
                walkTime+=Time.deltaTime*(movement.sqrMagnitude>.5f?10:2);
                // Old blockout visual fallback, not used by the articulated character.
                var pos=art.localPosition;pos.y=motion?0:Mathf.Sin(walkTime)* (movement.sqrMagnitude>.5f?.034f:.006f);art.localPosition=pos;
                if(swingTime>0&&!motion){swingTime-=Time.deltaTime;art.Rotate(0,Mathf.Sin(Mathf.Clamp01(swingTime/.23f)*Mathf.PI)*28*Time.deltaTime,0);}
            }
        }
    }
}




