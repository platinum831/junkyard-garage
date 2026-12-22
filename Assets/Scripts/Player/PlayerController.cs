using UnityEngine;

namespace JunkyardGarage
{
    /// <summary>On-foot mechanic. Moves relative to the camera and carries a small code-built body.</summary>
    public sealed class PlayerController : MonoBehaviour
    {
        public bool ControlEnabled { get; set; }
        public CharacterController Controller { get; private set; }

        private CameraDirector cameraDirector;
        private float verticalVelocity;

        public void Build()
        {
            gameObject.layer = GameBalance.PlayerLayer;

            Controller = gameObject.AddComponent<CharacterController>();
            Controller.height = 1.8f;
            Controller.radius = 0.32f;
            Controller.center = new Vector3(0f, 0.92f, 0f);
            Controller.stepOffset = 0.3f;
            Controller.slopeLimit = 45f;
            Controller.skinWidth = 0.04f;
            Controller.minMoveDistance = 0f;

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);

            Material denim = Mat.Lit(Mat.Hex("#3f5f86"), 0.12f, 0f);
            Material darkDenim = Mat.Lit(Mat.Hex("#2b435f"), 0.12f, 0f);
            Material skin = Mat.Lit(Mat.Hex("#d6a37a"), 0.15f, 0f);
            Material cap = Mat.Lit(Mat.Hex("#c26b2a"), 0.15f, 0f);
            Material boot = Mat.Lit(Mat.Hex("#2a241f"), 0.12f, 0f);

            Part(visual, PrimitiveType.Cylinder, "LegL", new Vector3(-0.14f, 0.41f, 0f), new Vector3(0.20f, 0.39f, 0.20f), denim);
            Part(visual, PrimitiveType.Cylinder, "LegR", new Vector3(0.14f, 0.41f, 0f), new Vector3(0.20f, 0.39f, 0.20f), denim);
            Part(visual, PrimitiveType.Cube, "BootL", new Vector3(-0.14f, 0.075f, 0.06f), new Vector3(0.24f, 0.15f, 0.36f), boot);
            Part(visual, PrimitiveType.Cube, "BootR", new Vector3(0.14f, 0.075f, 0.06f), new Vector3(0.24f, 0.15f, 0.36f), boot);
            Part(visual, PrimitiveType.Cube, "Torso", new Vector3(0f, 1.07f, 0f), new Vector3(0.56f, 0.62f, 0.34f), denim);
            Part(visual, PrimitiveType.Cube, "OverallBib", new Vector3(0f, 1.02f, 0.18f), new Vector3(0.36f, 0.34f, 0.03f), darkDenim);
            Part(visual, PrimitiveType.Cylinder, "ArmL", new Vector3(-0.37f, 1.08f, 0f), new Vector3(0.17f, 0.29f, 0.17f), denim, new Vector3(0f, 0f, -9f));
            Part(visual, PrimitiveType.Cylinder, "ArmR", new Vector3(0.37f, 1.08f, 0f), new Vector3(0.17f, 0.29f, 0.17f), denim, new Vector3(0f, 0f, 9f));
            Part(visual, PrimitiveType.Sphere, "HandL", new Vector3(-0.43f, 0.78f, 0f), new Vector3(0.18f, 0.18f, 0.18f), skin);
            Part(visual, PrimitiveType.Sphere, "HandR", new Vector3(0.43f, 0.78f, 0f), new Vector3(0.18f, 0.18f, 0.18f), skin);
            Part(visual, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.66f, 0f), new Vector3(0.38f, 0.42f, 0.38f), skin);
            Part(visual, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 1.86f, 0f), new Vector3(0.44f, 0.035f, 0.44f), cap);
            Part(visual, PrimitiveType.Cube, "CapBrim", new Vector3(0f, 1.835f, 0.19f), new Vector3(0.36f, 0.04f, 0.24f), cap);

            SetLayerRecursively(gameObject, GameBalance.PlayerLayer);
        }

        public void SetCamera(CameraDirector director)
        {
            cameraDirector = director;
        }

        public void SetControlEnabled(bool enabled)
        {
            ControlEnabled = enabled;
            if (!enabled)
            {
                verticalVelocity = 0f;
            }
        }

        public void Teleport(Vector3 position, float yaw)
        {
            if (Controller == null)
            {
                transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                return;
            }

            bool wasEnabled = Controller.enabled;
            Controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Controller.enabled = wasEnabled;
            verticalVelocity = 0f;
        }

        private void Update()
        {
            if (Controller == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            bool grounded = Controller.isGrounded;
            if (grounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            Vector3 planar = Vector3.zero;
            if (ControlEnabled && cameraDirector != null)
            {
                float horizontal = 0f;
                float vertical = 0f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) horizontal += 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) horizontal -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) vertical += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) vertical -= 1f;

                float speed = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 6.6f : 4.4f;
                Vector3 wish = Quaternion.Euler(0f, cameraDirector.FootYaw, 0f) * new Vector3(horizontal, 0f, vertical);
                if (wish.sqrMagnitude > 1f)
                {
                    wish.Normalize();
                }
                planar = wish * speed;

                if (wish.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(wish, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-12f * dt));
                }

                if (Input.GetKeyDown(KeyCode.Space) && grounded)
                {
                    verticalVelocity = 6.2f;
                }
            }

            verticalVelocity += -22f * dt;
            Controller.Move((planar + Vector3.up * verticalVelocity) * dt);

            if (transform.position.y < -6f)
            {
                Teleport(new Vector3(GameBalance.PlayerStart.x, 0.08f, GameBalance.PlayerStart.z), 0f);
            }
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material)
        {
            return Part(parent, type, name, localPos, localScale, material, Vector3.zero);
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material material, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = localScale;

            Collider collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
            return go;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
            {
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
            }
        }
    }
}
