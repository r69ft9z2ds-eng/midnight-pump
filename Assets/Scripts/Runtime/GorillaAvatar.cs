using UnityEngine;

namespace MidnightPump
{
    public class GorillaAvatar : MonoBehaviour
    {
        public Transform RootJoint;
        public Transform Torso;
        public Transform Head;
        public Transform LeftUpper;
        public Transform LeftLower;
        public Transform LeftHand;
        public Transform RightUpper;
        public Transform RightLower;
        public Transform RightHand;
        public float Height = 1.65f;

        Quaternion _leftUpperBind;
        Quaternion _leftLowerBind;
        Quaternion _rightUpperBind;
        Quaternion _rightLowerBind;
        Quaternion _headBind;
        Vector3 _leftUpperBindPos;
        Vector3 _rightUpperBindPos;

        public static GorillaAvatar Bind(GameObject root, float targetHeight, Color fur)
        {
            HideMarkers(root);
            var avatar = root.GetComponent<GorillaAvatar>() ?? root.AddComponent<GorillaAvatar>();
            avatar.RootJoint = FindBone(root.transform, "_rootJoint");
            avatar.Torso = FindBone(root.transform, "Bone_01");
            avatar.Head = FindBone(root.transform, "Bone.001_02");
            avatar.LeftUpper = FindBone(root.transform, "Bone.003.L_03");
            avatar.LeftLower = FindBone(root.transform, "Bone.004.L_04");
            avatar.LeftHand = FindBone(root.transform, "Bone.005.L_05");
            avatar.RightUpper = FindBone(root.transform, "Bone.003.R_013");
            avatar.RightLower = FindBone(root.transform, "Bone.004.R_014");
            avatar.RightHand = FindBone(root.transform, "Bone.005.R_015");
            avatar.FitToHeight(targetHeight);
            avatar.Tint(fur);
            avatar.CaptureBind();
            DisableImportedAnimation(root);
            return avatar;
        }

        public void FitToHeight(float targetHeight)
        {
            Bounds bounds = ComputeBounds();
            float height = Mathf.Max(0.05f, bounds.size.y);
            float scale = targetHeight / height;
            transform.localScale = transform.localScale * scale;
            bounds = ComputeBounds();
            Vector3 pos = transform.position;
            pos.y += -bounds.min.y;
            transform.position = pos;
            Height = targetHeight;
        }

        public void StandOn(float floorY)
        {
            Bounds bounds = ComputeBounds();
            Vector3 pos = transform.position;
            pos.y += floorY - bounds.min.y;
            transform.position = pos;
        }

        public void Tint(Color fur)
        {
            var block = new MaterialPropertyBlock();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.IndexOf("gt_rig_ico", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", fur);
                block.SetColor("_Color", fur);
                renderer.SetPropertyBlock(block);
            }
        }

        public void CaptureBind()
        {
            if (LeftUpper != null) { _leftUpperBind = LeftUpper.localRotation; _leftUpperBindPos = LeftUpper.localPosition; }
            if (LeftLower != null) _leftLowerBind = LeftLower.localRotation;
            if (RightUpper != null) { _rightUpperBind = RightUpper.localRotation; _rightUpperBindPos = RightUpper.localPosition; }
            if (RightLower != null) _rightLowerBind = RightLower.localRotation;
            if (Head != null) _headBind = Head.localRotation;
        }

        public void SolveArms(Vector3 leftTarget, Quaternion leftRot, Vector3 rightTarget, Quaternion rightRot)
        {
            SolveTwoBone(LeftUpper, LeftLower, LeftHand, leftTarget, leftRot);
            SolveTwoBone(RightUpper, RightLower, RightHand, rightTarget, rightRot);
        }

        public void FollowHead(Transform headTarget, float weight)
        {
            if (Head == null || headTarget == null) return;
            Quaternion look = Quaternion.LookRotation(headTarget.forward, Vector3.up);
            Head.rotation = Quaternion.Slerp(Head.rotation, look, weight);
        }

        public void ResetArms()
        {
            if (LeftUpper != null) LeftUpper.localRotation = _leftUpperBind;
            if (LeftLower != null) LeftLower.localRotation = _leftLowerBind;
            if (RightUpper != null) RightUpper.localRotation = _rightUpperBind;
            if (RightLower != null) RightLower.localRotation = _rightLowerBind;
            if (Head != null) Head.localRotation = _headBind;
        }

        public void AnimateWalk(float phase, float amount)
        {
            float swing = Mathf.Sin(phase) * 28f * amount;
            if (LeftUpper != null)
                LeftUpper.localRotation = _leftUpperBind * Quaternion.Euler(swing, 0f, 0f);
            if (RightUpper != null)
                RightUpper.localRotation = _rightUpperBind * Quaternion.Euler(-swing, 0f, 0f);
            if (Torso != null)
                Torso.localPosition = new Vector3(Torso.localPosition.x, Mathf.Abs(Mathf.Sin(phase)) * 0.015f, Torso.localPosition.z);
        }

        static void SolveTwoBone(Transform upper, Transform lower, Transform hand, Vector3 target, Quaternion handRot)
        {
            if (upper == null || lower == null || hand == null) return;
            Vector3 root = upper.position;
            float upperLen = Vector3.Distance(upper.position, lower.position);
            float lowerLen = Vector3.Distance(lower.position, hand.position);
            Vector3 toTarget = target - root;
            float dist = Mathf.Clamp(toTarget.magnitude, 0.02f, upperLen + lowerLen - 0.001f);
            Vector3 dir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : upper.forward;
            float cos = Mathf.Clamp((upperLen * upperLen + dist * dist - lowerLen * lowerLen) / (2f * upperLen * dist), -1f, 1f);
            float angle = Mathf.Acos(cos) * Mathf.Rad2Deg;
            Vector3 bendAxis = Vector3.Cross(dir, Vector3.up);
            if (bendAxis.sqrMagnitude < 0.001f) bendAxis = Vector3.Cross(dir, Vector3.right);
            bendAxis.Normalize();
            Vector3 elbowDir = Quaternion.AngleAxis(angle, bendAxis) * dir;
            Vector3 elbow = root + elbowDir * upperLen;
            upper.rotation = Quaternion.LookRotation((elbow - root).normalized, Vector3.up) * Quaternion.Euler(0f, 0f, 0f);
            // Align bone +Y (the rig's limb axis) toward the next joint.
            upper.rotation = Quaternion.FromToRotation(upper.up, (elbow - root).normalized) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(lower.up, (target - elbow).normalized) * lower.rotation;
            hand.rotation = handRot;
        }

        Bounds ComputeBounds()
        {
            var renderers = GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in renderers)
            {
                if (!r.enabled) continue;
                if (r.name.IndexOf("gt_rig_ico", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!any) bounds = new Bounds(transform.position + Vector3.up * 0.4f, new Vector3(0.4f, 0.84f, 0.4f));
            return bounds;
        }

        public static Transform FindBone(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }

        static void HideMarkers(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("gt_rig_ico", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    t.gameObject.SetActive(false);
            }
        }

        static void DisableImportedAnimation(GameObject root)
        {
            foreach (var animation in root.GetComponentsInChildren<Animation>(true))
                animation.enabled = false;
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
        }
    }

    public static class FurPalette
    {
        public static Color Resolve(string name)
        {
            switch ((name ?? "").ToLowerInvariant())
            {
                case "chestnut": return new Color(0.45f, 0.24f, 0.14f);
                case "slate": return new Color(0.35f, 0.40f, 0.46f);
                case "honey": return new Color(0.72f, 0.52f, 0.22f);
                case "umber": return new Color(0.32f, 0.20f, 0.12f);
                case "russet": return new Color(0.55f, 0.27f, 0.16f);
                case "charcoal": return new Color(0.18f, 0.18f, 0.20f);
                case "auburn": return new Color(0.50f, 0.22f, 0.16f);
                case "taupe": return new Color(0.48f, 0.42f, 0.36f);
                case "moss": return new Color(0.28f, 0.38f, 0.24f);
                case "ash": return new Color(0.55f, 0.55f, 0.52f);
                default: return new Color(0.42f, 0.28f, 0.18f);
            }
        }
    }
}
