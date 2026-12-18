#if UNITY_STANDALONE_OSX
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.IO;
namespace Littoral {
public class PreviewCheck:MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartCheck(){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-littoralQA")>=0)new GameObject("Render check").AddComponent<PreviewCheck>();
    }
    IEnumerator Save(string name){
        yield return new WaitForEndOfFrame();
        var frame=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,name+".png"),frame.EncodeToPNG());Destroy(frame);
        Debug.Log("LITTORAL captured "+Path.Combine(Application.temporaryCachePath,name+".png"));
    }
    IEnumerator Start(){
        Application.runInBackground=true;Application.targetFrameRate=60;
        var m=Object.FindAnyObjectByType<Match>();yield return new WaitForSeconds(1.5f);
        yield return Save("Menu");
        var keys=InputSystem.AddDevice<Keyboard>();var mouse=InputSystem.AddDevice<Mouse>();
        void SelectTestDevices(){keys.MakeCurrent();mouse.MakeCurrent();}
        InputSystem.onAfterUpdate+=SelectTestDevices;
        m.rules=2;m.Begin(false);m.view.Snap();
        yield return new WaitForSeconds(.55f);yield return Save("Serve");
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
        yield return new WaitForSeconds(.46f);InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return new WaitForSeconds(.65f);
        Debug.Log("LITTORAL mouse serve "+m.phase+" contacts "+m.contacts);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W,Key.LeftShift));
        yield return new WaitForSeconds(.62f);yield return Save("Rally");
        Debug.Log("LITTORAL sprint "+m.players[m.control].velocity+" position "+m.players[m.control].Pos);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Space));yield return new WaitForSeconds(.28f);
        Debug.Log("LITTORAL jump "+m.players[m.control].Pos.y);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Tab));yield return new WaitForSeconds(.12f);
        Debug.Log("LITTORAL swap "+m.control);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Escape));yield return new WaitForSecondsRealtime(.2f);
        Debug.Log("LITTORAL pause "+m.paused);yield return Save("Pause");
        InputSystem.QueueStateEvent(keys,new KeyboardState());m.Pause(false);
        m.Begin(true);m.view.Snap();yield return new WaitForSeconds(3.15f);yield return Save("Receive");
        yield return new WaitForSeconds(2.55f);yield return Save("Attack");
        foreach(Move shot in new[]{Move.Pass,Move.Set,Move.Spike}){
            m.Begin(false);m.phase=Phase.Rally;m.last=shot==Move.Pass?2:1;m.touches=shot==Move.Spike?2:1;
            m.lastMove=shot==Move.Pass?Move.Serve:shot==Move.Set?Move.Pass:Move.Set;
            Vector3 p=shot==Move.Pass?new Vector3(-1.4f,0,-5):shot==Move.Set?new Vector3(-1.35f,0,-2.84f):new Vector3(-1.8f,0,-1.27f);
            m.players[0].Place(p,-1);m.view.Snap();
            Vector3 target=p+(shot==Move.Pass?new Vector3(0,1.19f,.62f):shot==Move.Set?new Vector3(0,2.01f,.29f):new Vector3(.15f,2.82f,.23f));
            Vector3 start=target+new Vector3(.3f,1.55f,shot==Move.Pass?5:1.8f);
            m.ball.Hold(start);m.ball.Launch(VolleyBall.Solve(start,target,.79f,Vector3.zero),Vector3.zero);
            InputSystem.QueueStateEvent(keys,shot==Move.Pass?new KeyboardState(Key.E):new KeyboardState());
            InputSystem.QueueStateEvent(mouse,shot==Move.Set?new MouseState().WithButton(MouseButton.Right):shot==Move.Spike?new MouseState().WithButton(MouseButton.Left):new MouseState());
            yield return new WaitForSeconds(.665f);
            Debug.Log("LITTORAL input "+shot+" current "+(Mouse.current==mouse)+" left "+mouse.leftButton.isPressed+" right "+mouse.rightButton.isPressed+" action "+m.players[0].action+" age "+m.players[0].age);
            yield return new WaitForSeconds(.115f);yield return Save(shot.ToString());
            yield return new WaitForSeconds(.15f);
            Debug.Log("LITTORAL user "+shot+" registered "+m.lastMove+" by "+m.last+" contacts "+m.contacts);
            InputSystem.QueueStateEvent(keys,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return null;
        }
        m.Begin(true);
        for(int point=0;point<3;point++)m.score.Award(0);
        m.phase=Phase.Finished;yield return Save("Finish");
        InputSystem.onAfterUpdate-=SelectTestDevices;Application.Quit();
    }
}
}
#endif
