using UnityEngine;
namespace Championship {
    [ExecuteAlways]
    public sealed class CompetitionNet : MonoBehaviour {
        public enum Division { Men, Women }
        public Division division;
        public Transform assembly;
        public float Height => division == Division.Men ? 2.43f : 2.24f;
        public void Apply() {
            if (assembly) assembly.localPosition = Vector3.up * (Height - 2.43f);
        }
        void OnEnable() => Apply();
        void OnValidate() => Apply();
    }
}
