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
        if (leftLeaf == null || rightLeaf == null) return;
        Camera view = Camera.main;
        if (view != null && Input.GetKeyDown(KeyCode.E))
        {
            Vector3 local = transform.InverseTransformPoint(view.transform.position);
            if (Mathf.Abs(local.x) < 4.8f && Mathf.Abs(local.z) < interactDistance)
                open = !open;
        }
        float target = open ? -swingDegrees : 0f;
        leftLeaf.localRotation = Quaternion.RotateTowards(leftLeaf.localRotation,
            Quaternion.Euler(0f, target, 0f), swingSpeed * Time.deltaTime);
        rightLeaf.localRotation = Quaternion.RotateTowards(rightLeaf.localRotation,
            Quaternion.Euler(0f, -target, 0f), swingSpeed * Time.deltaTime);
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
        style.normal.textColor=new Color(1,.84f,.48f);
        GUI.Label(rect, open ? "[ E ]    CLOSE GATE" : "[ E ]    OPEN GATE",style);
        GUI.color=old;
    }
}
