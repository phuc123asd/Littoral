using UnityEngine;
namespace Littoral {
public class CourtsideScore:MonoBehaviour {
    public Match match;
    public Renderer[] bars;
    static readonly int[] bits={63,6,91,79,102,109,125,7,127,111};
    int last=-1;
    void LateUpdate(){
        if(match.score==null)return;
        int left=match.score.points[0],right=match.score.points[1];
        if(left*1000+right==last)return;
        last=left*1000+right;
        for(int i=0;i<4;i++){
            int number=i<2?left:right;
            int digit=i%2==0?number/10%10:number%10;
            for(int j=0;j<7;j++)bars[i*7+j].enabled=(bits[digit]&(1<<j))!=0;
        }
    }
}
}
