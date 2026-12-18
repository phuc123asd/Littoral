using UnityEngine;
using UnityEngine.InputSystem;
namespace Littoral {
[CreateAssetMenu(menuName="Littoral/Match settings")]
public class MatchSettings:ScriptableObject {
    public bool indoorService;
    [Min(2)] public int points=21, decider=15;
    [Range(1,3)] public int setsToWin=2;
    public float jog=3.75f, sprint=6.4f, acceleration=21, braking=26, jumpSpeed=4.15f;
    public Key forward=Key.W, back=Key.S, left=Key.A, right=Key.D, run=Key.LeftShift, jump=Key.Space;
    public Key pass=Key.E, defend=Key.Q, swap=Key.Tab, wide=Key.C, pause=Key.Escape;
    [Range(0,2)] public int attackButton=0, setButton=1;
    [Range(.001f,.04f)] public float aimSensitivity=.012f;
}
public enum Move { None, Pass, Set, Spike, Block, Dive, Serve, Jump, Landing, Recovery }
public enum Role { Receiver, Setter, Attacker, Defender, Blocker, Server }
public static class Court {
    public const float Net=2.43f, Radius=.105f, Step=.01f;
    public static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
    public static bool Inside(Vector3 p)=>Mathf.Abs(p.x)<=4 && Mathf.Abs(p.z)<=8;
    public static float Lead(Move m)=>m switch { Move.Serve=>.42f, Move.Spike=>.19f, Move.Block=>.26f, Move.Dive=>.24f, Move.Set=>.16f,_=>.18f };
    public static float Length(Move m)=>m switch { Move.Serve=>.88f, Move.Dive=>.9f, Move.Jump=>.76f, Move.Block=>.66f, Move.Landing=>.23f, Move.Recovery=>.36f, _=>.52f };
}
}
