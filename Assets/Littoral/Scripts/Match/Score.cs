using System;
using UnityEngine;
namespace Littoral {
public sealed class Score {
    public readonly int[] points=new int[2],sets=new int[2],total=new int[2],attacks=new int[2],aces=new int[2],blocks=new int[2],errors=new int[2],kills=new int[2];
    public readonly int[] order={0,0};
    public int serving, first, winner=-1, setNo=1, side=-1;
    public int normal,decider,needed;
    public int Target=>setNo==2*needed-1 && needed>1?decider:normal;
    public int Server=>serving*2+order[serving];
    public int End(int team)=>team==0?side:-side;
    public bool SetPoint(int t)=>points[t]>=Target-1 && points[t]>points[1-t];
    public bool MatchPoint(int t)=>sets[t]+1==needed && SetPoint(t);
    public Score(int n,int d,int s,int serve,int firstPlayer){
        normal=n;decider=d;needed=s;first=serving=serve;order[0]=firstPlayer;
    }
    public bool Award(int team){
        if(winner!=-1)return false;
        if(team!=serving){serving=team;order[team]^=1;}
        points[team]++;total[team]++;
        bool last=setNo==2*needed-1 && needed>1;
        if(points[team]>=Target && points[team]-points[1-team]>=2){
            if(++sets[team]==needed){winner=team;return true;}
            setNo++;side*=-1;points[0]=points[1]=0;first=serving=1-first;
            return true;
        }
        if((points[0]+points[1])%(last?5:7)==0)side*=-1;
        return false;
    }
}
}
