using UnityEngine;
using TMPro;
using System.Collections;


public class DialogoScript : MonoBehaviour
{


    public TextMeshProUGUI dialogoText;
    public string[] dialogoLines;

    public int currentLineIndex = 0;

    public float typingSpeed = 0.05f; 







    void Start()
    {
        
    }

    void Update()
    {
        
    }



    public void StartDialogo()
        {
            currentLineIndex = 0;
            dialogoText.text = "";
            StartCoroutine(TypeLine());
        }

        IEnumerator TypeLine()
        {
            string line = dialogoLines[currentLineIndex];
            dialogoText.text = "";

            foreach (char letter in line.ToCharArray())
            {
                dialogoText.text += letter;
                yield return new WaitForSeconds(typingSpeed);
            }
        }
}
