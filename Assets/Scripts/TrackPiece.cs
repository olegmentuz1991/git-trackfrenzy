using UnityEngine;

public enum PieceCategory { Straight, Turn, Slope }

public class TrackPiece : MonoBehaviour
{
    public PieceCategory category;

    public Transform[] spawnPoints;

    [Header("Stitching")]
    public Transform startSocket;   // можно не использовать, если pivot в начале
    public Transform endSocket;

    [Header("Metadata")]
    public float length = 10f;
    public int yawDelta;            // -90, 0, +90
    public float heightDelta;       // например -2, 0, +2 (или любая шкала)
}