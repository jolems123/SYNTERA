using UnityEngine;

namespace Syntera
{
    // Licensed FBX/glTF-derived prefabs are expected under Assets/Resources/Characters/.
    // Prefer an Avatar with Humanoid mapping and one Animator per imported character.
    // Missing prefabs use the procedural actor until production assets are supplied.
    public static class SynteraCharacterAssets
    {
        // Prefab file name for a display name: letters and digits only, words joined by "_".
        // "Rachel \"Raven\" Black" -> Rachel_Raven_Black, "Cllr. Olivia Grant" -> Cllr_Olivia_Grant.
        public static string PrefabKey(string character)
        {
            var sb = new System.Text.StringBuilder();
            bool gap = false;
            foreach (char c in character ?? "")
            {
                if (char.IsLetterOrDigit(c)) { if (gap && sb.Length > 0) sb.Append('_'); sb.Append(c); gap = false; }
                else gap = true;
            }
            return sb.ToString();
        }

        public static bool Attach(GameObject host, string character, bool player)
        {
            string key = PrefabKey(character);
            GameObject prefab = Resources.Load<GameObject>("Characters/" + key);
            if (prefab == null)
                prefab = Resources.Load<GameObject>("Characters/" + (player ? "Player" : "NPC_Default"));
            if (prefab == null) return false;
            GameObject model = Object.Instantiate(prefab, host.transform, false);
            model.name = "Licensed rigged visual - " + character;
            // Humanoid models have their origin at the feet; the host's origin is its middle. The host
            // capsule is also stretched, so undo its scale to keep the model's real proportions.
            var body = host.GetComponent<CharacterController>();
            float feet = body != null ? body.center.y - body.height * .5f : -1f;
            Vector3 scale = host.transform.lossyScale;
            Vector3 size = prefab.transform.localScale;
            model.transform.localPosition = new Vector3(0, feet, 0);
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = new Vector3(size.x / scale.x, size.y / scale.y, size.z / scale.z);
            foreach (var collider in model.GetComponentsInChildren<Collider>())
                collider.enabled = false; // Host CharacterController / NPC capsule owns collision.
            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || animator.runtimeAnimatorController == null)
            {
                Debug.LogWarning("SYNTERA character '" + character + "' has no verified Humanoid Avatar; using fallback.");
                Object.Destroy(model);
                return false;
            }
            Renderer primitive = host.GetComponent<Renderer>();
            if (primitive != null) primitive.enabled = false;
            var bridge = host.AddComponent<SynteraHumanoidMotionBridge>();
            bridge.Bind(animator);
            return true;
        }
    }

    public sealed class SynteraHumanoidMotionBridge : MonoBehaviour
    {
        private Animator animator;
        private Vector3 lastPosition;
        private bool speedParameter;
        private bool talkingParameter;

        public void Bind(Animator humanoid)
        {
            animator = humanoid;
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float)
                    speedParameter = true;
                if (parameter.name == "Talking" && parameter.type == AnimatorControllerParameterType.Bool)
                    talkingParameter = true;
            }
            lastPosition = transform.position;
        }

        public void SetTalking(bool state)
        {
            if (animator != null && talkingParameter) animator.SetBool("Talking", state);
        }

        private void Update()
        {
            if (animator == null) return;
            float speed = Vector3.Distance(transform.position, lastPosition) / Mathf.Max(Time.deltaTime, .01f);
            lastPosition = transform.position;
            if (speedParameter) animator.SetFloat("Speed", speed, .12f, Time.deltaTime);
        }
    }
}
