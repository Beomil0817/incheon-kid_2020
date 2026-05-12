using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using System;

public class AudioManager : MonoBehaviour
{
    public SoundSetting[] sounds;

    public static AudioManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);

        foreach (SoundSetting s in sounds)
        {
            s.source = gameObject.AddComponent<AudioSource>();
            s.source.clip = s._clip;

            s.source.volume = s._volume;
            s.source.pitch = s._pitch;
            s.source.loop = s._loop;
        }
    }

    //FindObjectOfType<AudioManager>().PlaySound("");
    public void PlaySound(string name)
    {
        SoundSetting s = Array.Find(sounds, sound => sound._name == name);
        s.source.Play();
    }

    ////FindObjectOfType<AudioManager>().StopSound("");
    public void StopSound(string name)
    {
        SoundSetting s = Array.Find(sounds, sound => sound._name == name);
        s.source.Stop();
    }
}
