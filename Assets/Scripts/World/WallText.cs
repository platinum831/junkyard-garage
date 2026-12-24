using UnityEngine;
namespace JunkyardGarage {
    public static class WallText {
        static Material ink;
        public static void Fit(TextMesh text,float width,float height) {
            text.font=UIFactory.Font;
            text.characterSize=.1f;
            if(!ink) ink=new Material(Resources.Load<Shader>("Shaders/WallText"));
            ink.mainTexture=text.font.material.mainTexture;
            var renderer=text.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var bounds=renderer.localBounds;
            float scale=Mathf.Min(width/Mathf.Max(.01f,bounds.size.x),height/Mathf.Max(.01f,bounds.size.y));
            text.transform.localScale=Vector3.one*scale;
            text.transform.localPosition-=text.transform.localRotation*(bounds.center*scale);
        }
    }
}
