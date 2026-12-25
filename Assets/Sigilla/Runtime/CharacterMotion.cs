using UnityEngine;
namespace Sigilla
{
    [DisallowMultipleComponent]
    public sealed class CharacterMotion:MonoBehaviour
    {
        public Animator animator;
        public GameObject xiphos;
        public GameObject trident;
        bool dead;
        void Awake(){if(!animator)animator=GetComponentInChildren<Animator>();if(animator){animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.CullUpdateTransforms;}}
        public void Move(bool moving){if(animator&&!dead)animator.SetBool("Moving",moving);}
        public void Attack(){if(animator&&!dead){animator.ResetTrigger("Dash");animator.SetTrigger("Attack");}}
        public void Dash(){if(animator&&!dead){animator.ResetTrigger("Attack");animator.SetTrigger("Dash");}}
        public void Die(){if(animator&&!dead){dead=true;animator.SetBool("Dead",true);}}
        public void Equip(RelicId id){if(xiphos)xiphos.SetActive(id!=RelicId.PoseidonTrident);if(trident)trident.SetActive(id==RelicId.PoseidonTrident);}
    }
}
