using Littoral;
using UnityEngine;
namespace Championship {
    public sealed class SurfaceContact : MonoBehaviour {
        public Match match;
        public Renderer finish;
        readonly Vector4[] positions=new Vector4[5];
        MaterialPropertyBlock block;
        static readonly int Bodies=Shader.PropertyToID("_ArenaBody");
        public void LateUpdate(){
            if(!match||!finish)return;
            block??=new MaterialPropertyBlock();
            for(int i=0;i<positions.Length;i++){
                Vector3 p=i==4?match.ball.transform.position:match.players[i].transform.position;
                positions[i]=new Vector4(p.x,p.y,p.z,Mathf.Clamp01(1-p.y*.58f));
            }
            block.SetVectorArray(Bodies,positions);finish.SetPropertyBlock(block);
        }
    }
}
