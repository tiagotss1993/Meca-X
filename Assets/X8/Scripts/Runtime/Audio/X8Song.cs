using UnityEngine;

/// <summary>Porte de Song.gd (Resource): música com introdução e loop. Assets > Create > X8 > Song.</summary>
[CreateAssetMenu(menuName = "X8/Song", fileName = "Song")]
public class X8Song : ScriptableObject
{
    public AudioClip intro;
    public AudioClip loop;
}
