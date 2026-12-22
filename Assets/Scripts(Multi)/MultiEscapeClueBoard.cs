using UnityEngine;

namespace FacilityEscape
{
    [RequireComponent(typeof(TextMesh))]
    public sealed class MultiEscapeClueBoard : MonoBehaviour
    {
        private void Awake() => Refresh();
        public void Refresh() => GetComponent<TextMesh>().text = string.Empty;

        public static string SymbolText(DialSymbol symbol)
        {
            switch (symbol)
            {
                case DialSymbol.Circle: return "O";
                case DialSymbol.Triangle: return "TRI";
                case DialSymbol.Square: return "[]";
                case DialSymbol.Star: return "*";
                case DialSymbol.Diamond: return "<>";
                case DialSymbol.Cross: return "+";
                default: return "?";
            }
        }
    }
}
