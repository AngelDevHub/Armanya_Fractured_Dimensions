using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Gamekit2D
{
    /// <summary>
    /// Controlador heredado de 2DGamekit silenciado para Armanya.
    /// La narrativa oficial usa StoryDialogueTrigger en español; se bloquea la activación de diálogos de Ellen.
    /// </summary>
    public class DialogueCanvasController : MonoBehaviour
    {
        public Animator animator;
        public TextMeshProUGUI textMeshProUGUI;

        protected Coroutine m_DeactivationCoroutine;
    
        protected readonly int m_HashActivePara = Animator.StringToHash ("Active");

        void Awake()
        {
            // Apagado al inicio para no mostrar tutoriales en inglés de Ellen
            gameObject.SetActive(false);
        }

        IEnumerator SetAnimatorParameterWithDelay (float delay)
        {
            yield return new WaitForSeconds (delay);
            if (animator != null) animator.SetBool(m_HashActivePara, false);
            gameObject.SetActive(false);
        }

        public void ActivateCanvasWithText (string text)
        {
            // Silenciado en Armanya: no mostrar mensajes de Ellen
            gameObject.SetActive(false);
        }

        public void ActivateCanvasWithTranslatedText (string phraseKey)
        {
            // Silenciado en Armanya: no mostrar mensajes de Ellen
            gameObject.SetActive(false);
        }

        public void DeactivateCanvasWithDelay (float delay)
        {
            gameObject.SetActive(false);
        }
    }
}
