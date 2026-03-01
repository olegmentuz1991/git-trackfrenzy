using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

public class TrackGenerator : MonoBehaviour
{
    [Header("Pool")]
    public List<TrackPiece> prefabs;

    [Header("Generation")]
    public int piecesToSpawn = 50;
    public Transform startAnchor; // где начинается трасса

    [Header("Rules")]
    public int maxConsecutiveTurns = 2;
    public int windowSize = 6;
    public int maxSameDirInWindow = 3;
    public int maxAbsoluteYaw = 270; // ограничение накопленного поворота (в градусах)

    [Header("Anti-loop (optional)")]
    public float minDistanceToStart = 20f;

    [Header("Loot")]
    public GameObject[] loot;
    public int chance;

    public GameObject finishLine;

    private readonly List<int> yawHistory = new(); // -1 left, +1 right, 0 straight
    private int cumulativeYaw; // суммарно по поворотам

    private Transform cursor; // текущая точка стыковки
    private Vector3 startPos;

    public GameObject player;
    public CinemachineCamera camController;

    void Start()
    {
        Generate();
    }

    public void Generate()
    {
        // очистка старых
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        yawHistory.Clear();
        cumulativeYaw = 0;

        startPos = startAnchor ? startAnchor.position : transform.position;

        // создаём "курсор" стыковки
        GameObject cursorGO = new GameObject("Cursor");
        cursorGO.transform.position = startAnchor ? startAnchor.position : transform.position;
        cursorGO.transform.rotation = startAnchor ? startAnchor.rotation : transform.rotation;
        cursor = cursorGO.transform;

        for (int i = 0; i < piecesToSpawn; i++)
        {
            var piecePrefab = PickNextPrefab();
            if (piecePrefab == null)
            {
                // если правила слишком жёсткие — просто ставим прямой
                piecePrefab = prefabs.FirstOrDefault(p => p.category == PieceCategory.Straight);
                if (piecePrefab == null) break;
            }

            var spawned = Instantiate(piecePrefab, transform);

            //if (i == piecesToSpawn - 1 && finishLine != null && spawned.endSocket != null)
            //{
            //    var pos = spawned.endSocket.position;
            //    var rot = spawned.endSocket.rotation;

            //    // чуть приподнять, чтобы не пересекался с дорогой
            //    pos += spawned.endSocket.up * 0.02f;

            //    Instantiate(finishLine, pos, rot, transform); // родитель = генератор
            //}
            PlaceBySockets(spawned);

            // обновляем правила
            RegisterPiece(spawned);

            SpawnLoot(spawned.gameObject);

            // анти-замыкание (простое)
            if (Vector3.Distance(cursor.position, startPos) < minDistanceToStart && i > 10)
            {
                // слишком близко к старту — в следующий раз запретим повороты на 1–2 шага
                yawHistory.Add(0);
            }
        }

        // после for(...)
        if (finishLine != null)
        {
            var fin = Instantiate(finishLine, cursor.position, cursor.rotation, transform);
            fin.transform.position += cursor.up * 0.02f; // чуть вверх
        }
        var p = transform.gameObject.GetComponentsInChildren<TrackPiece>()[1].endSocket.position;
        p.y += 10;
        var pl = Instantiate(player, p, Quaternion.identity);
        camController.Target = new CameraTarget { TrackingTarget = pl.transform };

        GameManager.instance.pc = pl.gameObject.GetComponent<PlayerController>();

        Destroy(cursorGO);
    }

    void SpawnLoot(GameObject obj)
    {
        var sp = obj.GetComponent<TrackPiece>().spawnPoints;
        for (int i = 0;i < sp.Length;i++)
        {
            var q = Random.Range(0, chance);
            if(q==0)
            {
                var l = Random.Range(0, loot.Length);
                Instantiate(loot[l], sp[i].position, Quaternion.identity);
            }
        }
    }

    private void PlaceBySockets(TrackPiece piece)
    {
        // ставим так, чтобы piece.start совпал с cursor
        Transform start = piece.startSocket ? piece.startSocket : piece.transform;
        Transform end = piece.endSocket;

        // временно ставим в ноль (важно чтобы сокеты были корректно настроены)
        piece.transform.position = cursor.position;
        piece.transform.rotation = cursor.rotation;

        if (piece.startSocket != null)
        {
            // компенсируем смещение startSocket
            Vector3 offset = piece.transform.position - start.position;
            piece.transform.position += offset;

            Quaternion rotOffset = cursor.rotation * Quaternion.Inverse(start.rotation);
            piece.transform.rotation = rotOffset * piece.transform.rotation;

            // после поворота снова компенсируем позицию
            offset = cursor.position - start.position;
            piece.transform.position += offset;
        }

        // двигаем курсор в конец
        cursor.position = end.position;
        cursor.rotation = end.rotation;
    }

    private TrackPiece PickNextPrefab()
    {
        // базовый пул
        var candidates = prefabs.Where(IsAllowed).ToList();
        if (candidates.Count == 0) return null;

        // весим кандидатов (простая “умная случайность”)
        float total = 0f;
        var weights = new float[candidates.Count];

        for (int i = 0; i < candidates.Count; i++)
        {
            float w = 1f;

            // если давно не было прямых — слегка повышаем шанс прямых
            if (candidates[i].category == PieceCategory.Straight)
                w *= (CountLastTurns(3) >= 2) ? 2.0f : 1.2f;

            // если накопленный yaw большой — повышаем шанс компенсирующего поворота/прямой
            if (Mathf.Abs(cumulativeYaw) > 180)
            {
                if (candidates[i].yawDelta == 0) w *= 1.6f;
                if (Mathf.Sign(candidates[i].yawDelta) != Mathf.Sign(cumulativeYaw)) w *= 2.2f;
            }

            weights[i] = w;
            total += w;
        }

        float r = Random.value * total;
        for (int i = 0; i < candidates.Count; i++)
        {
            r -= weights[i];
            if (r <= 0) return candidates[i];
        }
        return candidates[^1];
    }

    private bool IsAllowed(TrackPiece p)
    {
        int dir = p.yawDelta == 0 ? 0 : (p.yawDelta > 0 ? +1 : -1);

        // 1) подряд повороты
        if (p.category == PieceCategory.Turn && CountConsecutiveTurns() >= maxConsecutiveTurns)
            return false;

        // 2) слишком много одинаковых в окне
        if (dir != 0 && CountDirInWindow(dir, windowSize) >= maxSameDirInWindow)
            return false;

        // 3) не даём “дожать” до замыкания
        if (dir != 0)
        {
            int nextYaw = cumulativeYaw + p.yawDelta;
            if (Mathf.Abs(nextYaw) > maxAbsoluteYaw)
                return false;
        }

        // 4) если слишком близко к старту — временно не ставим повороты (простая страховка)
        if (Vector3.Distance(cursor.position, startPos) < minDistanceToStart && p.category == PieceCategory.Turn)
            return false;

        return true;
    }

    private void RegisterPiece(TrackPiece p)
    {
        int dir = p.yawDelta == 0 ? 0 : (p.yawDelta > 0 ? +1 : -1);
        yawHistory.Add(dir);
        cumulativeYaw += p.yawDelta;

        // ограничим память
        if (yawHistory.Count > 50) yawHistory.RemoveAt(0);
    }

    private int CountConsecutiveTurns()
    {
        int c = 0;
        for (int i = yawHistory.Count - 1; i >= 0; i--)
        {
            if (yawHistory[i] == 0) break;
            c++;
        }
        return c;
    }

    private int CountLastTurns(int lastN)
    {
        int c = 0;
        for (int i = yawHistory.Count - 1; i >= 0 && lastN > 0; i--, lastN--)
            if (yawHistory[i] != 0) c++;
        return c;
    }

    private int CountDirInWindow(int dir, int window)
    {
        int c = 0;
        for (int i = yawHistory.Count - 1; i >= 0 && window > 0; i--, window--)
            if (yawHistory[i] == dir) c++;
        return c;
    }
}