using System;

using UnityEngine;



namespace GorillaChess.Visuals;





internal sealed class PromotionPanelView : MonoBehaviour

{

    private readonly Transform[] _buttons = new Transform[4];

    private static readonly int[] Codes = { 5, 4, 3, 2 };

    private static readonly string[] Names = { "Q", "R", "B", "N" };



    internal void Build(ChessBoardView board, ChessPieceView pawn)

    {

        transform.SetParent(board.transform, true);

        Vector3 panelPosition = pawn.transform.position + board.transform.up * 0.38f;

        Camera? camera = Camera.main;

        Vector3 toPlayer = camera != null

            ? (camera.transform.position - panelPosition).normalized

            : board.transform.up;

        if (toPlayer.sqrMagnitude < 0.001f) toPlayer = board.transform.up;

        Vector3 panelUp = camera != null

            ? Vector3.ProjectOnPlane(camera.transform.up, toPlayer)

            : Vector3.ProjectOnPlane(board.transform.forward, toPlayer);

        if (panelUp.sqrMagnitude < 0.001f)

            panelUp = Vector3.ProjectOnPlane(board.transform.forward, toPlayer);

        if (panelUp.sqrMagnitude < 0.001f)

            panelUp = Vector3.ProjectOnPlane(board.transform.right, toPlayer);

        transform.SetPositionAndRotation(panelPosition,

            Quaternion.LookRotation(-toPlayer, panelUp.normalized));

        for (int i=0;i<4;i++)

        {

            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);

            go.name="Promotion_"+Names[i];

            go.transform.SetParent(transform,false);

            go.transform.localPosition=new Vector3((i-1.5f)*0.115f,0,0);

            go.transform.localScale=new Vector3(0.07f,0.055f,0.07f);

            Collider? collider=go.GetComponent<Collider>();

            if(collider!=null) Destroy(collider);

            var mat=new Material(FindCompatibleShader());

            mat.color=new Color(0.34f,0.21f,0.12f);

            go.GetComponent<Renderer>().material=mat;

            var label=new GameObject("Label").AddComponent<TextMesh>();

            label.transform.SetParent(transform,false);

            label.transform.localPosition=new Vector3((i-1.5f)*0.115f,0,-0.036f);

            label.transform.localRotation=Quaternion.identity;

            label.transform.localScale=Vector3.one;

            label.characterSize=0.032f; label.fontSize=48; label.anchor=TextAnchor.MiddleCenter;

            label.text=Names[i]; label.color=Color.white;

            _buttons[i]=go.transform;

        }

    }



    private static Shader FindCompatibleShader()

    {

        return Shader.Find("Universal Render Pipeline/Lit") ??

               Shader.Find("Sprites/Default") ??

               Shader.Find("Standard") ??

               Shader.Find("Hidden/InternalErrorShader");

    }



    internal bool TrySelect(Vector3 handPosition, out int pieceCode)

    {

        for(int i=0;i<_buttons.Length;i++)

        {

            Vector3 local = _buttons[i].InverseTransformPoint(handPosition);

            if(Mathf.Abs(local.x) <= 0.62f && Mathf.Abs(local.y) <= 0.62f && Mathf.Abs(local.z) <= 0.62f)

            { pieceCode=Codes[i]; return true; }

        }

        pieceCode=0; return false;

    }

}
