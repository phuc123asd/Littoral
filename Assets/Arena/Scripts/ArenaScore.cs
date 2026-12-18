using UnityEngine;
using Littoral;

namespace Championship {
    // The digits share a single texture. Only updated when the score changes.
    public sealed class ArenaScore : MonoBehaviour {
        public Match match;
        public Renderer[] displays, digits;
        public Material[] teams;
        MaterialPropertyBlock properties;
        void Awake() => properties = new MaterialPropertyBlock();
        static readonly int ST = Shader.PropertyToID("_BaseMap_ST");
        int lastLeft = -1, lastRight = -1, lastTeam = -1;
        public void LateUpdate() {
            if (!match || match.score == null) return;
            int left = match.score.points[0], right = match.score.points[1];
            if (lastTeam != match.teamChoice) {
                lastTeam = match.teamChoice;
                foreach (var face in displays) face.sharedMaterial = teams[lastTeam];
            }
            if (left == lastLeft && right == lastRight) return;
            lastLeft = left; lastRight = right;
            for(int i=0;i<digits.Length;i++) {
                int points = i%4 < 2 ? left : right;
                int n = (i%2==0 ? points/10 : points)%10;
                properties.SetVector(ST, new Vector4(.1f,1,n*.1f,0));
                digits[i].SetPropertyBlock(properties);
            }
        }
    }
}
