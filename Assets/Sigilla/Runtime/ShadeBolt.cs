using UnityEngine;
namespace Sigilla
{
    public sealed class ShadeBolt:MonoBehaviour
    {
        GameFlow game;Vector3 direction;float damage,age;
        public void Setup(GameFlow g,Vector3 dir,float d){game=g;direction=dir.normalized;damage=d;}
        void Update(){
            if(!game||!game.Run.IsCombat){Destroy(gameObject);return;}if(!game.CombatRunning)return;
            var next=transform.position+direction*(9.5f*Time.deltaTime);
            var hero=game.Hero;
            if(hero && Vector3.Distance(next,hero.transform.position+Vector3.up*.85f)<.72f){game.MonsterStrike(hero.transform.position,.8f,damage);Destroy(gameObject);return;}
            transform.position=next;age+=Time.deltaTime;if(age>2.7f)Destroy(gameObject);
        }
    }
}

