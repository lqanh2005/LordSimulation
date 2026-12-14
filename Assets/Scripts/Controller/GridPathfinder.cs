using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A* trên lưới GridController (8 hướng, không cắt góc).
/// Hai chế độ:
/// - <see cref="RoadOnly"/> = true (đã có Tòa thị chính, xem RoadNetwork.RoadOnlyMovement): CHỈ đi trên ô đường
///   và ô của công trình xuất phát / đích. Công trình không chạm đường thì không tới được -> FindPath trả false.
///   Người đang đứng ngoài mạng đường (đường bị phá dưới chân, đứng lệch ra cỏ) được bước ra ô đường gần nhất trước.
/// - RoadOnly = false (khu định cư sơ khai, chưa có Tòa thị chính): đi cả trên cỏ, ô ngoài đường tốn
///   <see cref="OffRoadCostMultiplier"/> lần nên vẫn ưu tiên đường.
/// Ô bị chặn: GridCell.IsOccupied (trừ công trình xuất phát / đích) hoặc có object decor (cây...).
/// Buffer được tái sử dụng giữa các lần tìm đường để tránh GC.
/// </summary>
public sealed class GridPathfinder
{
    private const int StraightCost = 10;
    private const int DiagonalCost = 14;

    private static readonly int[] DirX = { 1, -1, 0, 0, 1, 1, -1, -1 };
    private static readonly int[] DirY = { 0, 0, 1, -1, 1, -1, 1, -1 };

    private readonly GridController _grid;

    private int _width;
    private int _height;
    private int[] _gScore;
    private int[] _parent;
    private int[] _openStamp;
    private int[] _closedStamp;
    private int _stamp;

    // Binary min-heap (cho phép trùng node, bỏ qua node đã đóng khi pop)
    private int[] _heapNode = new int[256];
    private int[] _heapF = new int[256];
    private int _heapCount;

    private ushort _allowA;
    private ushort _allowB;
    private int _offRoadMult = 1;
    private bool _strict;

    private readonly List<Vector2Int> _escape = new List<Vector2Int>();
    private readonly Queue<int> _bfs = new Queue<int>();

    public int MaxExpandedNodes { get; set; } = 20000;

    /// <summary>Giá một bước ngoài đường so với một bước trên đường (≥ 1).</summary>
    public int OffRoadCostMultiplier { get; set; } = 12;

    /// <summary>Chỉ được đi trên đường (+ công trình xuất phát / đích).</summary>
    public bool RoadOnly { get; set; }

    /// <summary>Số ô tối đa được dò khi tìm ô đường gần nhất cho người đang đứng ngoài mạng đường.</summary>
    public int MaxEscapeNodes { get; set; } = 600;

    public GridPathfinder(GridController grid)
    {
        _grid = grid;
    }

    public bool IsValid => _grid != null;

    /// <summary>
    /// Tìm đường từ start → goal. Kết quả (gồm cả start và goal) ghi vào <paramref name="result"/>.
    /// allowA/allowB: id công trình được phép đi xuyên (nhà đang đứng, công trình đích).
    /// Trả false khi không có lối; ở chế độ RoadOnly, <paramref name="result"/> lúc đó có thể chứa đoạn
    /// bước ra ô đường gần nhất (đi tới đó rồi đứng chờ), hoặc rỗng (đứng yên).
    /// </summary>
    public bool FindPath(Vector2Int start, Vector2Int goal, ushort allowA, ushort allowB, List<Vector2Int> result)
    {
        result.Clear();
        if (_grid == null)
            return false;

        EnsureBuffers();

        start = Clamp(start);
        goal = Clamp(goal);

        if (start == goal)
        {
            result.Add(goal);
            return true;
        }

        _allowA = allowA;
        _allowB = allowB;
        _offRoadMult = Mathf.Max(1, OffRoadCostMultiplier);

        if (!RoadOnly)
        {
            _strict = false;
            return Search(start, goal, result);
        }

        // Chỉ đi trên đường. Đang đứng ngoài mạng -> bước ra ô đường gần nhất trước
        _escape.Clear();
        Vector2Int entry = start;
        if (!IsNetworkCell(start.x, start.y))
        {
            if (!FindNearestNetworkCell(start, goal, _escape))
                return false;   // kẹt hẳn: đứng yên
            entry = _escape[_escape.Count - 1];
        }

        _strict = true;
        bool found = entry == goal || Search(entry, goal, result);
        if (found && entry == goal)
        {
            result.Clear();
            result.Add(goal);
        }

        if (_escape.Count > 1)
        {
            _escape.RemoveAt(_escape.Count - 1);   // ô entry đã là phần tử đầu của result
            if (found)
            {
                result.InsertRange(0, _escape);
            }
            else
            {
                result.Clear();
                result.AddRange(_escape);
                result.Add(entry);
            }
        }

        return found;
    }

    private void NextStamp()
    {
        unchecked { _stamp++; }
        if (_stamp == 0)
        {
            System.Array.Clear(_openStamp, 0, _openStamp.Length);
            System.Array.Clear(_closedStamp, 0, _closedStamp.Length);
            _stamp = 1;
        }
    }

    private bool Search(Vector2Int start, Vector2Int goal, List<Vector2Int> result)
    {
        result.Clear();
        NextStamp();

        _heapCount = 0;
        int startIdx = ToIndex(start.x, start.y);
        int goalIdx = ToIndex(goal.x, goal.y);

        _gScore[startIdx] = 0;
        _parent[startIdx] = -1;
        _openStamp[startIdx] = _stamp;
        HeapPush(startIdx, Heuristic(start.x, start.y, goal.x, goal.y));

        int expanded = 0;
        while (_heapCount > 0)
        {
            int current = HeapPop();
            if (_closedStamp[current] == _stamp)
                continue;

            _closedStamp[current] = _stamp;

            if (current == goalIdx)
            {
                BuildResult(goalIdx, result);
                return true;
            }

            if (++expanded > MaxExpandedNodes)
                break;

            int cx = current % _width;
            int cy = current / _width;
            int currentG = _gScore[current];

            for (int d = 0; d < 8; d++)
            {
                int nx = cx + DirX[d];
                int ny = cy + DirY[d];
                if (nx < 0 || ny < 0 || nx >= _width || ny >= _height)
                    continue;

                int nIdx = ToIndex(nx, ny);
                if (_closedStamp[nIdx] == _stamp)
                    continue;

                bool isGoal = nIdx == goalIdx;
                if (!isGoal && !CanEnter(nx, ny))
                    continue;

                bool diagonal = d >= 4;
                bool onPath = IsOnPath(nx, ny, isGoal);
                if (diagonal)
                {
                    // Không cắt góc qua ô bị chặn
                    if (!IsWalkableOrGoal(cx + DirX[d], cy, goalIdx) || !IsWalkableOrGoal(cx, cy + DirY[d], goalIdx))
                        continue;

                    // Đang đi trên đường thì không cắt chéo qua bãi cỏ ở góc cua
                    if (onPath && IsOnPath(cx, cy, false)
                        && (!IsOnPath(cx + DirX[d], cy, false) || !IsOnPath(cx, cy + DirY[d], false)))
                        continue;
                }

                int stepCost = diagonal ? DiagonalCost : StraightCost;
                if (!onPath)
                    stepCost *= _offRoadMult;
                int tentative = currentG + stepCost;
                if (_openStamp[nIdx] == _stamp && tentative >= _gScore[nIdx])
                    continue;

                _openStamp[nIdx] = _stamp;
                _gScore[nIdx] = tentative;
                _parent[nIdx] = current;
                HeapPush(nIdx, tentative + Heuristic(nx, ny, goal.x, goal.y));
            }
        }

        return false;
    }

    /// <summary>
    /// Ô thuộc mạng đi lại khi RoadOnly: ô đường, hoặc ô của công trình xuất phát / đích.
    /// </summary>
    private bool IsNetworkCell(int x, int y)
    {
        if (!_grid.IsInside(x, y))
            return false;

        GridCell cell = _grid.GetCell(x, y);
        if (cell.OccupantBuildingId == 0)
            return false;
        if (cell.IsOccupied)
            return cell.OccupantBuildingId == _allowA || cell.OccupantBuildingId == _allowB;
        return !_grid.HasObject(x, y);   // ô đường
    }

    private bool CanEnter(int x, int y) => _strict ? IsNetworkCell(x, y) : IsWalkable(x, y);

    /// <summary>
    /// BFS 4 hướng qua ô đi được (cỏ, đường) tới ô mạng đường gần nhất (hoặc chính ô đích).
    /// Kết quả gồm cả start và ô tìm được.
    /// </summary>
    private bool FindNearestNetworkCell(Vector2Int start, Vector2Int goal, List<Vector2Int> path)
    {
        path.Clear();
        NextStamp();
        _bfs.Clear();

        int startIdx = ToIndex(start.x, start.y);
        int goalIdx = ToIndex(goal.x, goal.y);
        _parent[startIdx] = -1;
        _closedStamp[startIdx] = _stamp;
        _bfs.Enqueue(startIdx);

        int expanded = 0;
        while (_bfs.Count > 0)
        {
            int current = _bfs.Dequeue();
            int cx = current % _width;
            int cy = current / _width;
            if (current != startIdx && (current == goalIdx || IsNetworkCell(cx, cy)))
            {
                BuildResult(current, path);
                return true;
            }

            if (++expanded > MaxEscapeNodes)
                break;

            for (int d = 0; d < 4; d++)
            {
                int nx = cx + DirX[d];
                int ny = cy + DirY[d];
                if (nx < 0 || ny < 0 || nx >= _width || ny >= _height)
                    continue;

                int nIdx = ToIndex(nx, ny);
                if (_closedStamp[nIdx] == _stamp)
                    continue;
                // Ô bị chặn chỉ vào được nếu chính nó là ô mạng (công trình xuất phát / đích) hoặc ô đích
                if (nIdx != goalIdx && !IsWalkable(nx, ny) && !IsNetworkCell(nx, ny))
                    continue;

                _closedStamp[nIdx] = _stamp;
                _parent[nIdx] = current;
                _bfs.Enqueue(nIdx);
            }
        }

        return false;
    }

    public bool IsWalkable(int x, int y)
    {
        if (!_grid.IsInside(x, y))
            return false;

        // Ô có công trình (IsOccupied) → né, trừ công trình xuất phát / đích
        GridCell cell = _grid.GetCell(x, y);
        if (cell.IsOccupied)
            return cell.OccupantBuildingId == _allowA || cell.OccupantBuildingId == _allowB;

        return !_grid.HasObject(x, y);
    }

    /// <summary>
    /// Ô "đúng lối": ô đường (không chặn nhưng có id công trình), ô của công trình xuất phát / đích, hoặc ô đích.
    /// </summary>
    private bool IsOnPath(int x, int y, bool isGoal)
    {
        if (isGoal)
            return true;
        GridCell cell = _grid.GetCell(x, y);
        if (cell.OccupantBuildingId == 0)
            return false;
        if (!cell.IsOccupied)
            return true;
        return cell.OccupantBuildingId == _allowA || cell.OccupantBuildingId == _allowB;
    }

    private bool IsWalkableOrGoal(int x, int y, int goalIdx)
    {
        if (x < 0 || y < 0 || x >= _width || y >= _height)
            return false;
        return ToIndex(x, y) == goalIdx || CanEnter(x, y);
    }

    private void BuildResult(int goalIdx, List<Vector2Int> result)
    {
        int node = goalIdx;
        while (node >= 0)
        {
            result.Add(new Vector2Int(node % _width, node / _width));
            node = _parent[node];
        }

        result.Reverse();
    }

    private void EnsureBuffers()
    {
        int w = Mathf.Max(1, _grid.Width);
        int h = Mathf.Max(1, _grid.Height);
        if (_gScore != null && w == _width && h == _height)
            return;

        _width = w;
        _height = h;
        int size = w * h;
        _gScore = new int[size];
        _parent = new int[size];
        _openStamp = new int[size];
        _closedStamp = new int[size];
        _stamp = 0;
    }

    private Vector2Int Clamp(Vector2Int c)
    {
        return new Vector2Int(Mathf.Clamp(c.x, 0, _width - 1), Mathf.Clamp(c.y, 0, _height - 1));
    }

    private int ToIndex(int x, int y) => y * _width + x;

    private static int Heuristic(int ax, int ay, int bx, int by)
    {
        int dx = Mathf.Abs(ax - bx);
        int dy = Mathf.Abs(ay - by);
        int min = dx < dy ? dx : dy;
        int max = dx < dy ? dy : dx;
        return DiagonalCost * min + StraightCost * (max - min);
    }

    private void HeapPush(int node, int f)
    {
        if (_heapCount == _heapNode.Length)
        {
            System.Array.Resize(ref _heapNode, _heapCount * 2);
            System.Array.Resize(ref _heapF, _heapCount * 2);
        }

        int i = _heapCount++;
        while (i > 0)
        {
            int p = (i - 1) >> 1;
            if (_heapF[p] <= f)
                break;
            _heapNode[i] = _heapNode[p];
            _heapF[i] = _heapF[p];
            i = p;
        }

        _heapNode[i] = node;
        _heapF[i] = f;
    }

    private int HeapPop()
    {
        int result = _heapNode[0];
        _heapCount--;
        if (_heapCount == 0)
            return result;

        int lastNode = _heapNode[_heapCount];
        int lastF = _heapF[_heapCount];
        int i = 0;
        while (true)
        {
            int l = i * 2 + 1;
            if (l >= _heapCount)
                break;
            int r = l + 1;
            int c = r < _heapCount && _heapF[r] < _heapF[l] ? r : l;
            if (_heapF[c] >= lastF)
                break;
            _heapNode[i] = _heapNode[c];
            _heapF[i] = _heapF[c];
            i = c;
        }

        _heapNode[i] = lastNode;
        _heapF[i] = lastF;
        return result;
    }
}
