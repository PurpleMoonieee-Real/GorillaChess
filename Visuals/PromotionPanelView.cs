using System;
using UnityEngine;

namespace GorillaChess.Visuals;

/// <summary>Four world-space promotion choices displayed above the promoting pawn.</summary>
internal sealed class PromotionPanelView : MonoBehaviour
{
    private readonly Transform[] _buttons = new Transform[4];
    private static readonly int[] Codes = { 5, 4, 3, 2 };
    private static readonly string[] Names = { "Q", "R", "B", "N" };

    internal void Build(ChessBoardView board, ChessPieceView pawn)
    {
        transform.SetParent(board.transform, true);
        transform.position = pawn.transform.position + board.transform.up * 0.20f;
        transform.rotation = board.transform.rotation;
        for (int i=0;i<4;i++)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name="Promotion_"+Names[i];
            go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3((i-1.5f)*0.085f,0,0);
            go.transform.localScale=new Vector3(0.07f,0.055f,0.07f);
            var mat=new Material(FindCompatibleShader());
            mat.color=new Color(0.34f,0.21f,0.12f);
            go.GetComponent<Renderer>().material=mat;
            var label=new GameObject("Label").AddComponent<TextMesh>();
            label.transform.SetParent(transform,false);
            label.transform.localPosition=new Vector3((i-1.5f)*0.085f,0.056f,0);
            label.transform.localRotation=Quaternion.Euler(90,0,0);
            label.transform.localScale=Vector3.one;
            label.characterSize=0.055f; label.fontSize=64; label.anchor=TextAnchor.MiddleCenter;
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
            if(Vector3.Distance(handPosition,_buttons[i].position)<0.09f)
            { pieceCode=Codes[i]; return true; }
        pieceCode=0; return false;
    }
}
