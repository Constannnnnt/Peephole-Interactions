using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioPlayer : Singleton<AudioPlayer>
{

    [SerializeField]
    private AudioSource m_selectSound;

    [SerializeField]
    private AudioSource m_missSound;
    // Start is called before the first frame update
   

    IEnumerator onPlayNotificationSounds(string type)
    {
        if (type == "select") {
            m_selectSound.Play();
        } else if (type == "miss")
        {
            m_missSound.Play();
        }
        yield return new WaitForSeconds(0.1f);
    }

    public void PlayNotificationSound(string type)
    {
        StartCoroutine(onPlayNotificationSounds(type));
    }
}
