using UnityEngine;

namespace ArrowPuzzle
{
    public class DontDestroyThis : MonoBehaviour
    {
        private void Awake() => DontDestroyOnLoad(gameObject);
    }
}