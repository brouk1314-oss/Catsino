using UnityEngine;
public static class CasinoDamageNumberMotion
{
    public static void Evaluate(CasinoUiSettings settings,float t,Vector2 direction,out Vector2 offset,out float opacity)
    {
        t=Mathf.Clamp01(t);
        opacity=Mathf.SmoothStep(0,1,t/.16f)*(1-Mathf.SmoothStep(0,1,(t-.46f)/.54f));
        offset=direction*(settings.damageNumberTravel*t);
        offset.y-=4*t*(1-t)*settings.damageNumberArcHeight;
    }
}
