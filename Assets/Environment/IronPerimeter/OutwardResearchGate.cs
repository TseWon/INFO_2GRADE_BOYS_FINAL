using UnityEngine;

public class OutwardResearchGate : MonoBehaviour
{
    [SerializeField] Transform leftLeaf;
    [SerializeField] Transform rightLeaf;
    [SerializeField] float interactDistance = 4.0f;
    [SerializeField] float swingDegrees = 100f;
    [SerializeField] float swingSpeed = 100f;
    [SerializeField] bool open;

    public bool IsOpen => open;
    public void Configure(Transform left, Transform right)
    {
        leftLeaf = left;
        rightLeaf = right;
    }

    void Update()
    {
        if (Time.timeScale == 0 || leftLeaf == null || rightLeaf == null) return;
        Camera view = Camera.main;
        if (view != null && Input.GetKeyDown(KeyCode.E))
        {
            Vector3 local = transform.InverseTransformPoint(view.transform.position);
            if (Mathf.Abs(local.x) < 4.8f && Mathf.Abs(local.z) < interactDistance)
                open = !open;
        }
        if (movingTo != open) {
            movingTo = open;
            startAngle = Mathf.DeltaAngle(0,leftLeaf.localEulerAngles.y);
            elapsed = 0;
            if (open) PlayHinge(gameObject);
        }
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed * swingSpeed / Mathf.Max(1,swingDegrees));
        float k = open ? (t < .8f ? 1.045f*t*t/.64f : 1+.045f*Mathf.Cos((t-.8f)*31.416f)*(1-t)*5)
                       : Mathf.SmoothStep(0,1,t);
        float angle = Mathf.LerpUnclamped(startAngle,open ? -swingDegrees : 0,k);
        leftLeaf.localRotation=Quaternion.Euler(0,angle,0);
        rightLeaf.localRotation=Quaternion.Euler(0,-angle,0);
    }
    bool movingTo;
    float elapsed,startAngle;
    Font promptFont;
    public static void PlayHinge(GameObject host){
        // Breviceps, Creaky Metal Door and Spooky Wind, CC0, freesound.org/s/683012
        var clip=Resources.Load<AudioClip>("D9/SteelGate");
        if(!clip)return;
        var sound=new GameObject("Hinge sound");
        sound.transform.SetParent(host.transform,false);
        var source=sound.AddComponent<AudioSource>();
        Destroy(sound,2.6f);
        source.clip=clip;
        source.volume=.55f;
        source.Play();
        source.SetScheduledEndTime(AudioSettings.dspTime+2.5);
    }

    public void SetOpen(bool value) => open = value;

    void OnGUI()
    {
        Camera view = Camera.main;
        if (view == null) return;
        Vector3 local = transform.InverseTransformPoint(view.transform.position);
        if (Mathf.Abs(local.x) >= 4.8f || Mathf.Abs(local.z) >= interactDistance) return;
        var rect = new Rect(Screen.width * .5f - 112f, Screen.height * .63f, 224f, 42f);
        var old=GUI.color;
        GUI.color=new Color(.025f,.055f,.06f,.94f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=Color.white;
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=18};
        if(!promptFont)promptFont=Font.CreateDynamicFontFromOSFont("Malgun Gothic",18);
        style.font=promptFont;
        style.normal.textColor=new Color(1,.84f,.48f);
        GUI.Label(rect, open ? "[ E ]    대문 닫기" : "[ E ]    대문 열기",style);
        GUI.color=old;
    }
}
