using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimPool : MonoBehaviour
{
    [SerializeField] public AnimatorOverrideController[] animationPool; 

    public void SetAnimationPack(Animator overrider, int idAnimation)
    {
        overrider.runtimeAnimatorController = animationPool[idAnimation];
    }
}
