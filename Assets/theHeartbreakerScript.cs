using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public class theHeartbreakerScript : MonoBehaviour
{
    // Setup
    public KMAudio Audio;
    public KMBombInfo bomb;
    public KMBombModule module;

    public KMSelectable[] buttons;
    public KMSelectable sacrificeButton;
    public KMSelectable resetButton;
    public GameObject[] buttonObjs;
    public TextMesh[] textNumbers;
    public Material[] buttonMat;

    private int moduleId;
    private static int moduleIdCounter = 1;
    private bool moduleSolved;

    public Color originalColor;
    private List<int> _numberPositions = new List<int>();
    private List<int> _colorPositions = new List<int>();
    private bool isAnimating;
    private int submitDigit = 1;
    private bool isResetting;
    private ModuleState state;

#pragma warning disable 0414
    private readonly string TwitchHelpMessage = "!{0} a1 b2 c3 [Press the tiles at these coordinates.] | !{0} sacrifice [Sacrifice the bottom-right tile.] | !{0} reset [Fully reset the module.]";
#pragma warning restore 0414

    private void Awake()
    {
        moduleId = moduleIdCounter++;
        for (int i = 0; i < buttons.Length; i++)
        {
            int j = i;
            buttons[i].OnInteract += delegate ()
            {
                ButtonPress(j);
                return false;
            };
        }
        sacrificeButton.OnInteract += delegate ()
        {
            SacrificePress();
            return false;
        };
        resetButton.OnInteract += delegate ()
        {
            if (!moduleSolved && !isResetting)
                StartCoroutine(ResetAnim());
            return false;
        };
    }

    private void Start()
    {
        DoSetup();
        state = ModuleState.Initial;
        SetTextAlpha(0f);
    }

    private void SetTextAlpha(float alpha)
    {
        Color color = originalColor;
        color.a = alpha;
        foreach (TextMesh textMesh in textNumbers)
        {
            textMesh.color = color;
        }
    }

    private IEnumerator ResetAnim()
    {
        isResetting = true;
        Debug.LogFormat("[The Heartbreaker #{0}] Module has been fully reset.", moduleId);
        while (isAnimating)
        {
            yield return null;
        }
        for (int gap = _numberPositions.IndexOf(0); gap != 24; gap = _numberPositions.IndexOf(0))
        {
            int next;
            if (gap % 5 < 4)
            {
                next = gap + 1;
            }
            else
            {
                next = gap + 5;
            }
            Audio.PlaySoundAtTransform("tile", buttons[gap].transform);
            yield return StartCoroutine(ExecuteSwap(next, gap));
        }
        DoSetup();
        submitDigit = 1;
        state = ModuleState.Memorizing;
        yield return StartCoroutine(FadeText(false));
        isResetting = false;
        yield break;
    }

    private void DoSetup()
    {
        // Shuffle the button numbers.
        _numberPositions = Enumerable.Range(1, 24).ToArray().Shuffle().ToList();
        _numberPositions.Add(0);
        _colorPositions = Enumerable.Repeat(0, 24).ToList();
        _colorPositions.Add(-1);
        Debug.LogFormat("[The Heartbreaker #{0}] Board:", moduleId);
        for (int i = 0; i < 5; i++)
        {
            Debug.LogFormat("[The Heartbreaker #{0}] {1} {2} {3} {4} {5}", moduleId, _numberPositions[5 * i].ToString("00"), _numberPositions[1 + 5 * i].ToString("00"), _numberPositions[2 + 5 * i].ToString("00"), _numberPositions[3 + 5 * i].ToString("00"), _numberPositions[4 + 5 * i].ToString("00"));
        }
        // If it is blank, disable it; otherwise change the number.
        for (int j = 0; j < _numberPositions.Count; j++)
        {
            buttonObjs[j].GetComponent<MeshRenderer>().material = buttonMat[0];
            buttonObjs[j].transform.localPosition = GetTileLocation(j);
            buttonObjs[j].SetActive(_numberPositions[j] != 0);
            textNumbers[j].text = _numberPositions[j].ToString();
        }
    }

    private void ButtonPress(int pos)
    {
        buttons[pos].AddInteractionPunch(0.5f);
        if (isAnimating || isResetting)
        {
            return;
        }
        ModuleState moduleState = state;
        if (moduleState == ModuleState.Initial)
        {
            state = ModuleState.Memorizing;
            StartCoroutine(FadeText(false));
            return;
        }
        if (moduleState == ModuleState.Memorizing)
        {
            state = ModuleState.Playing;
            StartCoroutine(FadeText(true));
            return;
        }
        if (moduleState != ModuleState.Playing)
        {
            return;
        }
        // Check if the empty space is adjacent to the currently pressed button.
        int num = _numberPositions.IndexOf(0);
        if (GetAdjacents(pos).Contains(num))
        {
            Audio.PlaySoundAtTransform("tile", buttons[pos].transform);
            StartCoroutine(ExecuteSwap(pos, num));
        }
        else
        {
            Audio.PlaySoundAtTransform("buzzer", buttons[pos].transform);
        }
    }

    private void SacrificePress()
    {
        if (moduleSolved || isAnimating || isResetting || state != ModuleState.Playing || _numberPositions[24] == 0)
        {
            return;
        }
        if (_numberPositions[24] != submitDigit)
        {
            module.HandleStrike();
            state = ModuleState.Memorizing;
            StartCoroutine(FadeText(false));
            return;
        }
        Audio.PlaySoundAtTransform("disarmed", sacrificeButton.transform);
        _numberPositions[24] = -1;
        _colorPositions[24] = 1;
        textNumbers[24].text = string.Empty;
        buttonObjs[24].GetComponent<MeshRenderer>().material = buttonMat[1];
        submitDigit++;
        if (submitDigit == 25)
        {
            moduleSolved = true;
            GetComponent<KMBombModule>().HandlePass();
            Audio.PlaySoundAtTransform("solve", transform);
            SetupSolvedPuzzle();
            return;
        }
        Debug.LogFormat("[The Heartbreaker #{0}] Board:", moduleId);
        for (int j = 0; j < 5; j++)
        {
            Debug.LogFormat("[The Heartbreaker #{0}] {1} {2} {3} {4} {5}", moduleId, _numberPositions[5 * j].ToString("00"), _numberPositions[1 + 5 * j].ToString("00"), _numberPositions[2 + 5 * j].ToString("00"), _numberPositions[3 + 5 * j].ToString("00"), _numberPositions[4 + 5 * j].ToString("00"));
        }
        int pos = _numberPositions.IndexOf(_numberPositions.Where(i => i > 0).Min());
        Debug.LogFormat("[The Heartbreaker #{0}] The next digit, {1}, is at {2}.", moduleId, submitDigit, GetCoord(pos));
    }

    private string GetCoord(int pos)
    {
        return "ABCDE"[pos % 5].ToString() + (pos / 5 + 1).ToString();
    }

    private IEnumerator ExecuteSwap(int aIx, int bIx)
    {
        isAnimating = true;
        // Animate the button moving into the gap.
        float duration = 0.1f;
        float elapsed = 0f;
        Vector3 posA = GetTileLocation(aIx);
        Vector3 posB = GetTileLocation(bIx);
        while (elapsed < duration)
        {
            buttonObjs[aIx].transform.localPosition = new Vector3(Easing.InOutQuad(elapsed, posA.x, posB.x, duration), 0f, Easing.InOutQuad(elapsed, posA.z, posB.z, duration));
            yield return null;
            elapsed += Time.deltaTime;
        }
        // Return the source button to its assigned position, then swap the displayed data.
        buttonObjs[aIx].transform.localPosition = new Vector3(posA.x, 0f, posA.z);
        int numA = _numberPositions[aIx];
        int numB = _numberPositions[bIx];
        _numberPositions[aIx] = numB;
        _numberPositions[bIx] = numA;
        int colA = _colorPositions[aIx];
        int colB = _colorPositions[bIx];
        _colorPositions[aIx] = colB;
        _colorPositions[bIx] = colA;
        buttonObjs[aIx].SetActive(false);
        buttonObjs[bIx].SetActive(true);
        string str = (_numberPositions[bIx] != -1) ? _numberPositions[bIx].ToString() : string.Empty;
        textNumbers[bIx].text = str;
        buttonObjs[bIx].GetComponent<MeshRenderer>().material = buttonMat[_colorPositions[bIx]];
        isAnimating = false;
        yield break;
    }

    private IEnumerator FadeText(bool fadeOut)
    {
        isAnimating = true;
        float duration = 0.5f;
        float elapsed = 0f;
        float start = fadeOut ? 1f : 0f;
        float end = fadeOut ? 0f : 1f;
        while (elapsed < duration)
        {
            SetTextAlpha(Mathf.Lerp(start, end, elapsed / duration));
            yield return null;
            elapsed += Time.deltaTime;
        }
        SetTextAlpha(end);
        isAnimating = false;
        yield break;
    }

    private Vector3 GetTileLocation(int pos)
    {
        float x = (pos % 5 - 2) * 0.02f;
        float z = (pos / 5 - 2) * -0.02f;
        return new Vector3(x, 0f, z);
    }

    private IEnumerable<int> GetAdjacents(int pos)
    {
        if (pos % 5 > 0)
        {
            yield return pos - 1;
        }
        if (pos % 5 < 4)
        {
            yield return pos + 1;
        }
        if (pos / 5 > 0)
        {
            yield return pos - 5;
        }
        if (pos / 5 < 4)
        {
            yield return pos + 5;
        }
        yield break;
    }

    private void GenerateSolvedMaterials()
    {
        List<Material> materials = buttonMat.ToList();
        for (int i = 0; i < 24; i++)
        {
            int green = Mathf.RoundToInt(100f + (float)(i % 5) * 37.5f);
            int blue = Mathf.RoundToInt(100f + (float)(i / 5) * 37.5f);
            Material material = new Material(buttonMat[2])
            {
                color = new Color32(0, (byte)green, (byte)blue, byte.MaxValue)
            };
            materials.Add(material);
        }
        buttonMat = materials.ToArray();
    }

    private void SetupSolvedPuzzle()
    {
        int actualGap = _numberPositions.IndexOf(0);
        int start = buttonMat.Length;
        GenerateSolvedMaterials();
        _colorPositions = Enumerable.Range(start, 24).ToList();
        _colorPositions.Add(-1);
        int colorGap = 24;
        int previousGap = -1;
        for (int i = 0; i < 200; i++)
        {
            List<int> adjacentPositions = GetAdjacents(colorGap).Where(p => p != previousGap).ToList();
            int nextGap = adjacentPositions[UnityEngine.Random.Range(0, adjacentPositions.Count)];
            _colorPositions[colorGap] = _colorPositions[nextGap];
            _colorPositions[nextGap] = -1;
            previousGap = colorGap;
            colorGap = nextGap;
        }
        while (colorGap != actualGap)
        {
            int nextGap;
            if (colorGap % 5 < actualGap % 5)
            {
                nextGap = colorGap + 1;
            }
            else if (colorGap % 5 > actualGap % 5)
            {
                nextGap = colorGap - 1;
            }
            else if (colorGap / 5 < actualGap / 5)
            {
                nextGap = colorGap + 5;
            }
            else
            {
                nextGap = colorGap - 5;
            }
            _colorPositions[colorGap] = _colorPositions[nextGap];
            _colorPositions[nextGap] = -1;
            colorGap = nextGap;
        }
        for (int j = 0; j < 25; j++)
        {
            if (j != actualGap)
            {
                buttonObjs[j].GetComponent<MeshRenderer>().material = buttonMat[_colorPositions[j]];
            }
        }
    }

    private IEnumerator ProcessTwitchCommand(string command)
    {
        command = command.Trim().ToUpperInvariant();
        Match i = Regex.Match(command, "^\\s*reset\\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (i.Success)
        {
            yield return null;
            resetButton.OnInteract.Invoke();
            yield break;
        }
        i = Regex.Match(command, "^\\s*(sacrifice|submit)\\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        if (i.Success)
        {
            yield return null;
            sacrificeButton.OnInteract.Invoke();
            yield break;
        }
        string[] coords = command.Split(new char[]
        {
            ' ',
            ',',
            ';'
        }, StringSplitOptions.RemoveEmptyEntries);
        List<int> presses = new List<int>();
        foreach (string coord in coords)
        {
            if (coord.Length != 2 || coord[0] < 'A' || coord[0] > 'E' || coord[1] < '1' || coord[1] > '5')
            {
                yield return "sendtochaterror Invalid coordinate: " + coord;
                yield break;
            }
            int col = (int)(coord[0] - 'A');
            int row = (int)(coord[1] - '1');
            presses.Add(row * 5 + col);
        }
        if (presses.Count == 0)
        {
            yield break;
        }
        yield return null;
        foreach (int pos in presses)
        {
            while (isAnimating || isResetting)
            {
                yield return null;
            }
            if (_numberPositions[pos] == 0)
            {
                yield return "sendtochaterror " + GetCoord(pos) + " is the empty space.";
                yield break;
            }
            if (state == ModuleState.Playing && !GetAdjacents(pos).Contains(_numberPositions.IndexOf(0)))
            {
                yield return "sendtochaterror " + GetCoord(pos) + " is not adjacent to the empty space.";
                yield break;
            }
            buttons[pos].OnInteract.Invoke();
            yield return new WaitForSeconds(0.05f);
        }
        yield break;
    }

    private IEnumerator TwitchHandleForcedSolve()
    {
        yield return null;
        StartCoroutine(Autosolve());
        yield break;
    }

    private IEnumerator Autosolve()
    {
        while (!moduleSolved)
        {
            while (isAnimating || isResetting)
            {
                yield return true;
            }
            if (moduleSolved)
            {
                yield break;
            }
            if (state != ModuleState.Playing)
            {
                int pos = _numberPositions.FindIndex((int n) => n != 0);
                buttons[pos].OnInteract.Invoke();
                yield return new WaitForSeconds(0.1f);
            }
            else
            {
                int targetPos = _numberPositions.IndexOf(submitDigit);
                int gapPos = _numberPositions.IndexOf(0);
                if (targetPos == -1 || gapPos == -1)
                {
                    throw new InvalidOperationException("Invalid board state");
                }
                List<int> moves = FindPath(targetPos, gapPos);
                if (moves == null)
                {
                    throw new InvalidOperationException("No path found");
                }
                if (moves.Count > 0)
                {
                    buttons[moves[0]].OnInteract.Invoke();
                    yield return new WaitForSeconds(0.05f);
                }
                else
                {
                    sacrificeButton.OnInteract.Invoke();
                    yield return new WaitForSeconds(0.1f);
                }
            }
        }
        yield break;
    }

    private List<int> FindPath(int targetPos, int gapPos)
    {
        Queue<PuzzleState> queue = new Queue<PuzzleState>();
        HashSet<int> hashSet = new HashSet<int>();
        queue.Enqueue(new PuzzleState(targetPos, gapPos, new List<int>()));
        hashSet.Add(targetPos * 25 + gapPos);
        while (queue.Count > 0)
        {
            PuzzleState puzzleState = queue.Dequeue();
            if (puzzleState.Target == 24)
            {
                return puzzleState.Moves;
            }
            foreach (int num in GetAdjacents(puzzleState.Gap))
            {
                int num2 = (num != puzzleState.Target) ? puzzleState.Target : puzzleState.Gap;
                int num3 = num;
                int item = num2 * 25 + num3;
                if (hashSet.Add(item))
                {
                    List<int> moves = new List<int>(puzzleState.Moves)
                    {
                        num
                    };
                    queue.Enqueue(new PuzzleState(num2, num3, moves));
                }
            }
        }
        return null;
    }

    public enum ModuleState
    {
        Initial,
        Memorizing,
        Playing
    }

    private class PuzzleState
    {
        public PuzzleState(int target, int gap, List<int> moves)
        {
            Target = target;
            Gap = gap;
            Moves = moves;
        }

        public int Target;
        public int Gap;
        public List<int> Moves;
    }
}
