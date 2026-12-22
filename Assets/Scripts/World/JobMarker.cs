using UnityEngine;
using UnityEngine.Rendering;

namespace JunkyardGarage
{
    /// <summary>One tall glowing marker that shows the current job target.</summary>
    public sealed class JobMarker : MonoBehaviour
    {
        private Transform diamond;
        private Material beamMaterial;
        private Material discMaterial;
        private Material diamondMaterial;
        private Color baseColor;
        private const float BeamAlpha = 0.20f;
        private const float DiscAlpha = 0.34f;

        public void Build()
        {
            Material beam = Mat.Instance(Mat.Transparent(new Color(0.3f, 0.9f, 1f, BeamAlpha)));
            Material disc = Mat.Instance(Mat.Transparent(new Color(0.3f, 0.9f, 1f, DiscAlpha)));
            Material gem = Mat.Instance(Mat.Unlit(new Color(0.3f, 0.9f, 1f, 1f)));
            beamMaterial = beam;
            discMaterial = disc;
            diamondMaterial = gem;

            GameObject beamGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beamGo.name = "Beam";
            RemoveCollider(beamGo);
            beamGo.transform.SetParent(transform, false);
            beamGo.transform.localPosition = new Vector3(0f, 7f, 0f);
            beamGo.transform.localScale = new Vector3(2.2f, 7f, 2.2f);
            SetupRenderer(beamGo, beamMaterial);

            GameObject discGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            discGo.name = "Disc";
            RemoveCollider(discGo);
            discGo.transform.SetParent(transform, false);
            discGo.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            discGo.transform.localScale = new Vector3(5.4f, 0.015f, 5.4f);
            SetupRenderer(discGo, discMaterial);

            GameObject gemGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gemGo.name = "Diamond";
            RemoveCollider(gemGo);
            gemGo.transform.SetParent(transform, false);
            gemGo.transform.localPosition = new Vector3(0f, 4.2f, 0f);
            gemGo.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            gemGo.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            SetupRenderer(gemGo, diamondMaterial);
            diamond = gemGo.transform;

            gameObject.SetActive(false);
        }

        public void Show(Vector3 worldPosition, Color color)
        {
            baseColor = color;
            transform.position = new Vector3(worldPosition.x, 0f, worldPosition.z);
            if (beamMaterial != null)
            {
                beamMaterial.SetColor("_Color", new Color(color.r, color.g, color.b, BeamAlpha));
            }
            if (discMaterial != null)
            {
                discMaterial.SetColor("_Color", new Color(color.r, color.g, color.b, DiscAlpha));
            }
            if (diamondMaterial != null)
            {
                diamondMaterial.SetColor("_Color", new Color(
                    Mathf.Lerp(color.r, 1f, 0.35f),
                    Mathf.Lerp(color.g, 1f, 0.35f),
                    Mathf.Lerp(color.b, 1f, 0.35f),
                    1f));
            }
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (diamond == null)
            {
                return;
            }

            diamond.Rotate(0f, 80f * Time.deltaTime, 0f, Space.World);
            Vector3 local = diamond.localPosition;
            local.y = 4.2f + Mathf.Sin(Time.time * 2.2f) * 0.22f;
            diamond.localPosition = local;

            if (beamMaterial != null)
            {
                float pulse = 0.8f + 0.2f * Mathf.Sin(Time.time * 3f);
                beamMaterial.SetColor("_Color", new Color(baseColor.r, baseColor.g, baseColor.b, BeamAlpha * pulse));
            }
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }
        }

        private static void SetupRenderer(GameObject go, Material material)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}
