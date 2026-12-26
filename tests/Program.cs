using EnemyPathfinding.Common;

int failures = 0;
int passes = 0;

void Check(string name, bool condition)
{
    if (condition)
    {
        passes++;
        Console.WriteLine($"PASS {name}");
        return;
    }

    failures++;
    Console.WriteLine($"FAIL {name}");
}

TestTiles FlatGrid(int width = 30, int height = 25, int floorY = 20)
{
    var grid = new TestTiles(0, 0, width, height);
    for (int x = 0; x < width; x++)
        grid.Set(x, floorY, TileKind.Solid);
    return grid;
}

void FillColumn(TestTiles grid, int x, int topY, int bottomY, TileKind kind = TileKind.Solid)
{
    for (int y = topY; y <= bottomY; y++)
        grid.Set(x, y, kind);
}

bool PathIsValid(PathGrid grid, List<TilePoint> path, int bodyHeight)
{
    if (path.Count == 0)
        return false;
    foreach (TilePoint point in path)
    {
        if (!grid.IsStand(point.X, point.Y, bodyHeight))
            return false;
    }
    for (int i = 1; i < path.Count; i++)
    {
        TilePoint a = path[i - 1];
        TilePoint b = path[i];
        int dx = Math.Abs(a.X - b.X);
        if (dx < 1 || dx > 4)
            return false;
        if (dx > 1)
        {
            int direction = b.X > a.X ? 1 : -1;
            int arcFeetY = Math.Min(a.Y, b.Y) - 1;
            int topY = arcFeetY - bodyHeight + 1;
            int bottomY = b.Y > a.Y ? b.Y : arcFeetY;
            for (int x = a.X + direction; x != b.X; x += direction)
            {
                for (int y = topY; y <= bottomY; y++)
                {
                    if (grid.BlocksBody(x, y))
                        return false;
                }
            }
        }
    }
    return true;
}

// ---------- PathGrid ----------

{
    var grid = new TestTiles(10, 20, 4, 3);
    Check("grid out of bounds reads solid", grid.Grid.Get(9, 20) == TileKind.Solid && grid.Grid.Get(14, 20) == TileKind.Solid && grid.Grid.Get(10, 23) == TileKind.Solid);
    grid.Set(11, 21, TileKind.Platform);
    Check("grid stores platform", grid.Grid.Get(11, 21) == TileKind.Platform);
    Check("platform is floor but not body blocker", grid.Grid.IsFloor(11, 21) && !grid.Grid.BlocksBody(11, 21));
    grid.Set(12, 22, TileKind.Solid);
    grid.Set(12, 20, TileKind.Solid);
    Check("solid blocks body", grid.Grid.BlocksBody(12, 22));
    Check("stand needs floor and body room", grid.Grid.IsStand(12, 21, 1) && !grid.Grid.IsStand(12, 21, 2));
    Check("body height checks ceiling cells", grid.Grid.IsStand(13, 22, 1) && !grid.Grid.IsStand(12, 23, 3));
    bool threw = false;
    try
    {
        _ = new PathGrid(0, 0, 0, 5, (x, y) => (TileKind.Empty, false));
    }
    catch (ArgumentOutOfRangeException)
    {
        threw = true;
    }
    Check("grid rejects zero width", threw);
}

// ---------- Straight walking ----------

{
    TestTiles grid = FlatGrid();
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 3, MaxFall: 18, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(3, 19);
    var goal = new TilePoint(10, 19);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("straight path reaches goal", path.Count == 8 && path[0] == start && path[^1] == goal);
    Check("straight path stays on floor", path.TrueForAll(p => p.Y == 19) && PathIsValid(grid.Grid, path, 3));
    Check("straight path is monotonic", path.TrueForAll(p => p.X >= 3 && p.X <= 10));

    var radiusSettings = settings with { GoalRadiusX = 1 };
    List<TilePoint> radiusPath = GridPathfinder.FindPath(grid.Grid, start, goal, radiusSettings);
    Check("goal radius accepts nearby stand cell", radiusPath.Count == 7 && radiusPath[^1] == new TilePoint(9, 19));

    var leftGoal = new TilePoint(1, 19);
    List<TilePoint> leftPath = GridPathfinder.FindPath(grid.Grid, start, leftGoal, settings);
    Check("path walks left", leftPath.Count == 3 && leftPath[^1] == leftGoal && leftPath[1].X == 2);
}

// ---------- Start and goal validation ----------

{
    TestTiles grid = FlatGrid();
    var settings = new PathSettings();
    Check("start inside solid returns empty", GridPathfinder.FindPath(grid.Grid, new TilePoint(3, 20), new TilePoint(10, 19), settings).Count == 0);
    Check("floating start is not a stand cell", !GridPathfinder.FindPath(grid.Grid, new TilePoint(3, 17), new TilePoint(10, 19), settings).Any());
    Check("invalid settings return empty", GridPathfinder.FindPath(grid.Grid, new TilePoint(3, 19), new TilePoint(10, 19), settings with { BodyHeight = 0 }).Count == 0);
}

// ---------- Detour around a wall via floating steps and bridge ----------

{
    const int width = 30;
    const int height = 26;
    const int groundY = 22;
    var grid = new TestTiles(0, 0, width, height);
    for (int x = 0; x < width; x++)
        grid.Set(x, groundY, TileKind.Solid);

    // Floating bridge deck at stand height 9 (floor row y=10), connected to the wall top.
    for (int x = 6; x <= 20; x++)
        grid.Set(x, 10, TileKind.Solid);

    // Wall under the bridge blocking the direct ground route (x=10..11, y=11..21).
    for (int x = 10; x <= 11; x++)
        FillColumn(grid, x, 11, 21);

    // Floating steps up to the bridge from the left, rising 4 tiles each.
    grid.Set(4, 18, TileKind.Solid);
    grid.Set(5, 14, TileKind.Solid);

    var settings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 18, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(8, 21);
    var goal = new TilePoint(14, 9);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);

    Check("detour path exists", path.Count > 0);
    Check("detour path starts and ends correctly", path.Count > 0 && path[0] == start && path[^1] == goal);
    Check("detour path is valid", PathIsValid(grid.Grid, path, 3));
    Check("detour moves away from player first", path.Count > 1 && path[1] == new TilePoint(7, 21));
    Check("detour walks left under the bridge to the step base", path.Exists(p => p == new TilePoint(5, 21)) && path.IndexOf(new TilePoint(5, 21)) < path.IndexOf(new TilePoint(4, 17)));
    Check("detour climbs the floating steps", path.Exists(p => p == new TilePoint(4, 17)) && path.Exists(p => p == new TilePoint(5, 13)) && path.Exists(p => p == new TilePoint(6, 9)));
    Check("detour crosses the bridge over the wall", path.Exists(p => p == new TilePoint(10, 9)) && path.Exists(p => p == new TilePoint(11, 9)) && path.Exists(p => p == new TilePoint(14, 9)));
    Check("detour passes under the bridge on the ground first", path.IndexOf(new TilePoint(8, 21)) < path.IndexOf(new TilePoint(8, 9)));
    Check("detour never cuts through obstacle", path.TrueForAll(p => !grid.Grid.BlocksBody(p.X, p.Y)));

    List<TilePoint> shortJump = GridPathfinder.FindPath(grid.Grid, start, goal, settings with { MaxJump = 3 });
    Check("steps higher than MaxJump are unreachable", shortJump.Count == 0);

    List<TilePoint> tinyBudget = GridPathfinder.FindPath(grid.Grid, start, goal, settings with { MaxNodes = 5 });
    Check("node budget limits search", tinyBudget.Count == 0);
}

// ---------- Jumping across gaps and low obstacles ----------

{
    var grid = FlatGrid(width: 24);
    grid.Set(8, 20, TileKind.Empty);
    grid.Set(9, 20, TileKind.Empty);
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 10, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(4, 19);
    var goal = new TilePoint(14, 19);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("gap jump crosses a two tile gap", path.Count > 0 && path[^1] == goal);
    Check("gap jump path is valid", PathIsValid(grid.Grid, path, 3));
    Check("gap jump skips the missing floor", path.Exists(p => p == new TilePoint(7, 19)) && path.Exists(p => p == new TilePoint(10, 19)));

    var wideGrid = FlatGrid(width: 24);
    wideGrid.Set(8, 20, TileKind.Empty);
    wideGrid.Set(9, 20, TileKind.Empty);
    wideGrid.Set(10, 20, TileKind.Empty);
    List<TilePoint> widePath = GridPathfinder.FindPath(wideGrid.Grid, start, goal, settings);
    Check("gap jump crosses a three tile gap", widePath.Count > 0 && widePath[^1] == goal && PathIsValid(wideGrid.Grid, widePath, 3));

    var tooWideGrid = FlatGrid(width: 24);
    for (int x = 8; x <= 11; x++)
        tooWideGrid.Set(x, 20, TileKind.Empty);
    Check("a four tile gap is too wide to jump", GridPathfinder.FindPath(tooWideGrid.Grid, start, goal, settings).Count == 0);

    var blockGrid = FlatGrid(width: 24);
    blockGrid.Set(8, 19, TileKind.Solid);
    List<TilePoint> blockPath = GridPathfinder.FindPath(blockGrid.Grid, start, goal, settings);
    Check("jumps over a one tile obstacle", blockPath.Count > 0 && blockPath[^1] == goal && PathIsValid(blockGrid.Grid, blockPath, 3));
    Check("jump over obstacle skips the blocked tile", blockPath.Exists(p => p == new TilePoint(7, 19)) && blockPath.Exists(p => p == new TilePoint(9, 19)) && !blockPath.Exists(p => p.X == 8));

    var tallBlockGrid = FlatGrid(width: 24);
    tallBlockGrid.Set(8, 19, TileKind.Solid);
    tallBlockGrid.Set(8, 18, TileKind.Solid);
    Check("two tile obstacle cannot be cleared by a gap jump", GridPathfinder.FindPath(tallBlockGrid.Grid, start, goal, settings with { MaxJump = 1 }).Count == 0);

    var dropGrid = new TestTiles(0, 0, 24, 26);
    for (int x = 0; x < 24; x++)
    {
        if (x == 8 || x == 9)
            continue;
        dropGrid.Set(x, x < 8 ? 18 : 22, TileKind.Solid);
    }
    var dropSettings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 12, GoalRadiusX: 0, GoalRadiusY: 0);
    List<TilePoint> dropPath = GridPathfinder.FindPath(dropGrid.Grid, new TilePoint(4, 17), new TilePoint(14, 21), dropSettings);
    Check("gap jump reaches a lower ledge across a pit", dropPath.Count > 0 && dropPath[^1] == new TilePoint(14, 21) && PathIsValid(dropGrid.Grid, dropPath, 3));
}

// ---------- Jump limits ----------

{
    var grid = new TestTiles(0, 0, 12, 16);
    for (int x = 0; x < 12; x++)
        grid.Set(x, 14, TileKind.Solid);
    // Ledge 3 tiles high at x=8..11 (stand y=10), ground stands y=13.
    for (int x = 8; x < 12; x++)
        FillColumn(grid, x, 11, 13);
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 3, MaxFall: 6, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(4, 13);
    var goal = new TilePoint(9, 10);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("jump up a 3 tile ledge allowed", path.Count > 0 && path[^1] == goal && path.Exists(p => p == new TilePoint(7, 13)) && path.Exists(p => p == new TilePoint(8, 10)));
    Check("jump path is valid", PathIsValid(grid.Grid, path, 3));

    List<TilePoint> shortJump = GridPathfinder.FindPath(grid.Grid, start, goal, settings with { MaxJump = 2 });
    Check("jump up a 3 tile ledge rejected when MaxJump is 2", shortJump.Count == 0);
}

// ---------- Dropping down a ledge ----------

{
    var grid = new TestTiles(0, 0, 16, 22);
    for (int x = 0; x <= 5; x++)
        FillColumn(grid, x, 10, 19);
    for (int x = 6; x < 16; x++)
        grid.Set(x, 20, TileKind.Solid);
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 3, MaxFall: 12, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(3, 9);
    var goal = new TilePoint(10, 19);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("drop path reaches lower ground", path.Count > 0 && path[^1] == goal);
    Check("drop path falls off the ledge at x=6", path.Exists(p => p == new TilePoint(6, 19)));
    Check("drop path is valid", PathIsValid(grid.Grid, path, 3));

    List<TilePoint> tooFar = GridPathfinder.FindPath(grid.Grid, start, goal, settings with { MaxFall = 3 });
    Check("drop deeper than MaxFall rejected", tooFar.Count == 0);
}

// ---------- Body clearance ----------

{
    var grid = FlatGrid();
    FillColumn(grid, 5, 10, 17);
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 3, MaxFall: 6, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(2, 19);
    var goal = new TilePoint(8, 19);
    Check("tall enemy cannot pass a 2 tile opening", GridPathfinder.FindPath(grid.Grid, start, goal, settings).Count == 0);
    List<TilePoint> shorter = GridPathfinder.FindPath(grid.Grid, start, goal, settings with { BodyHeight = 2 });
    Check("short enemy passes a 2 tile opening", shorter.Count == 7 && shorter[^1] == goal);
}

// ---------- Platforms ----------

{
    var grid = new TestTiles(0, 0, 14, 24);
    for (int x = 0; x < 14; x++)
    {
        if (x >= 5 && x <= 8)
            grid.Set(x, 20, TileKind.Platform);
        else
            grid.Set(x, 20, TileKind.Solid);
    }
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 3, MaxFall: 6, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(2, 19);
    var goal = new TilePoint(11, 19);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("enemy walks across platforms", path.Count == 10 && path[^1] == goal);

    var highGrid = FlatGrid();
    highGrid.Set(5, 18, TileKind.Platform);
    Check("platform does not block a body", highGrid.Grid.IsStand(5, 19, 3));
}

// ---------- Hazards (liquids) ----------

{
    var grid = new TestTiles(0, 0, 6, 6);
    grid.SetHazard(2, 3, true);
    Check("grid stores hazard", grid.Grid.IsHazard(2, 3) && !grid.Grid.IsHazard(1, 3));
    Check("hazard blocks body", grid.Grid.BlocksBody(2, 3));
    Check("out of bounds is not a hazard", !grid.Grid.IsHazard(-1, 3) && !grid.Grid.IsHazard(6, 3));
    grid.Set(2, 4, TileKind.Solid);
    Check("hazard cell is not a stand cell", !grid.Grid.IsStand(2, 3, 1) && grid.Grid.IsFloor(2, 4));
    grid.SetHazard(2, 3, false);
    Check("clearing hazard restores the cell", !grid.Grid.IsHazard(2, 3) && grid.Grid.IsStand(2, 3, 1));
}

{
    TestTiles grid = FlatGrid(width: 20);
    for (int x = 8; x <= 10; x++)
    {
        for (int y = 17; y <= 19; y++)
            grid.SetHazard(x, y, true);
    }
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 10, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(4, 19);
    var goal = new TilePoint(15, 19);
    Check("hazard pool blocks the direct route", GridPathfinder.FindPath(grid.Grid, start, goal, settings).Count == 0);
    for (int x = 8; x <= 10; x++)
    {
        for (int y = 17; y <= 19; y++)
            grid.SetHazard(x, y, false);
    }
    Check("clearing the pool allows the route", GridPathfinder.FindPath(grid.Grid, start, goal, settings).Count > 0);
}

{
    TestTiles grid = FlatGrid(width: 20);
    grid.SetHazard(8, 19, true);
    grid.SetHazard(9, 19, true);
    for (int x = 6; x <= 12; x++)
        grid.Set(x, 16, TileKind.Solid);
    var settings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 10, GoalRadiusX: 0, GoalRadiusY: 0);
    var start = new TilePoint(3, 19);
    var goal = new TilePoint(15, 19);
    List<TilePoint> path = GridPathfinder.FindPath(grid.Grid, start, goal, settings);
    Check("path routes over a bridge around a hazard pool", path.Count > 0 && path[^1] == goal && PathIsValid(grid.Grid, path, 3));
    Check("hazard detour uses the bridge", path.Exists(p => p.Y == 15) && path.TrueForAll(p => !grid.Grid.IsHazard(p.X, p.Y)));
}

// ---------- TryFindStand ----------

{
    TestTiles grid = FlatGrid();
    Check("finds floor below airborne feet", GridPathfinder.TryFindStand(grid.Grid, 7, 16, 3, 5, out TilePoint stand) && stand == new TilePoint(7, 19));
    Check("no stand when floor is out of drop range", !GridPathfinder.TryFindStand(grid.Grid, 7, 16, 3, 2, out _));
    grid.Set(7, 16, TileKind.Solid);
    Check("solid tile stops the downward scan", !GridPathfinder.TryFindStand(grid.Grid, 7, 16, 3, 5, out _));
}

// ---------- StuckTracker ----------

{
    var tracker = new StuckTracker();
    Check("fresh tracker does not trigger", !tracker.Observe(true, true, true, 100f));
    bool triggered = false;
    for (int i = 0; i < 29; i++)
        triggered |= tracker.Observe(true, true, true, 100f);
    Check("stuck tracker waits for 30 no progress ticks", !triggered && tracker.NoProgressTicks == 29);
    Check("stuck tracker triggers at 30 no progress ticks", tracker.Observe(true, true, true, 100f) && tracker.NoProgressTicks == StuckTracker.ActivationTicks);
}

{
    var tracker = new StuckTracker();
    bool triggered = false;
    for (int i = 0; i < 60; i++)
        triggered |= tracker.Observe(true, true, true, 100f - i * 5f);
    Check("stuck tracker reset by progress", !triggered);
}

{
    var tracker = new StuckTracker();
    bool triggered = false;
    for (int i = 0; i < 50; i++)
        triggered |= tracker.Observe(true, true, false, 100f);
    Check("not blocked never triggers stuck", !triggered && tracker.NoProgressTicks >= StuckTracker.ActivationTicks);
    Check("becoming blocked after stalled window triggers", tracker.Observe(true, true, true, 100f));
}

{
    var tracker = new StuckTracker();
    bool triggered = false;
    for (int i = 0; i < 45; i++)
        triggered |= tracker.Observe(true, false, true, 100f);
    Check("airborne enemy does not activate", !triggered && tracker.NoProgressTicks >= StuckTracker.ActivationTicks);
    Check("landing after stalled window activates", tracker.Observe(true, true, true, 100f));
}

{
    var tracker = new StuckTracker();
    for (int i = 0; i < 20; i++)
        tracker.Observe(true, true, true, 100f);
    Check("not pursuing resets the tracker", !tracker.Observe(false, true, true, 100f) && tracker.NoProgressTicks == 0 && float.IsPositiveInfinity(tracker.BestDistance));
    tracker.Observe(true, true, true, 100f);
    Check("fresh baseline does not count as no progress", tracker.NoProgressTicks == 0 && tracker.BestDistance == 100f);
    tracker.Observe(true, true, true, 100f);
    tracker.Observe(true, true, true, 100f);
    Check("no progress accumulates after baseline", tracker.NoProgressTicks == 2);
    tracker.ResetProgress();
    Check("reset progress clears accumulated ticks", tracker.NoProgressTicks == 0 && float.IsPositiveInfinity(tracker.BestDistance) && !tracker.Observe(true, true, true, 100f));

    var custom = new StuckTracker();
    bool customTriggered = custom.Observe(true, true, true, 100f, 10);
    for (int i = 0; i < 9; i++)
        customTriggered |= custom.Observe(true, true, true, 100f, 10);
    Check("custom activation waits for its own tick count", !customTriggered && custom.Observe(true, true, true, 100f, 10));
    var zero = new StuckTracker();
    Check("zero activation count is treated as one tick", !zero.Observe(true, true, true, 100f, 0) && zero.Observe(true, true, true, 100f, 0));
}

// ---------- PathSteering ----------

{
    Check("waypoint center x", PathSteering.WaypointCenterX(new TilePoint(3, 5)) == 56f);
    Check("waypoint feet y", PathSteering.WaypointFeetY(new TilePoint(3, 5)) == 96f);
    Check("direction deadzone", PathSteering.DirectionTo(100f, 102f) == 0);
    Check("direction right", PathSteering.DirectionTo(100f, 103f) == 1);
    Check("direction left", PathSteering.DirectionTo(100f, 97f) == -1);

    Check("rise level", PathSteering.RiseTiles(96f, new TilePoint(3, 5)) == 0);
    Check("rise one tile", PathSteering.RiseTiles(96f, new TilePoint(3, 4)) == 1);
    Check("rise three tiles", PathSteering.RiseTiles(96f, new TilePoint(3, 2)) == 3);
    Check("rise below", PathSteering.RiseTiles(96f, new TilePoint(3, 8)) == 0);
    Check("rise ignores small float noise", PathSteering.RiseTiles(94f, new TilePoint(3, 4)) == 1);

    Check("reached waypoint tolerance", PathSteering.ReachedWaypoint(56f, 96f, new TilePoint(3, 5)));
    Check("waypoint horizontally too far", !PathSteering.ReachedWaypoint(63f, 96f, new TilePoint(3, 5)));
    Check("waypoint vertically too far", !PathSteering.ReachedWaypoint(56f, 109f, new TilePoint(3, 5)));
    Check("waypoint vertical tolerance", PathSteering.ReachedWaypoint(56f, 84f, new TilePoint(3, 5)));

    const float bodyWidth = 18f;
    float edge = 5f * PathSteering.TileSize;
    bool rightDrop = PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(5, 6), 96f, bodyWidth, true, out float rightDropX);
    Check("right ledge drop clears the rim across the deadzone", rightDrop && rightDropX - PathSteering.HorizontalDeadzone - bodyWidth * 0.5f > edge);
    bool leftDrop = PathSteering.TryLedgeDropX(new TilePoint(5, 5), new TilePoint(4, 6), 96f, bodyWidth, true, out float leftDropX);
    Check("left ledge drop clears the rim across the deadzone", leftDrop && leftDropX + PathSteering.HorizontalDeadzone + bodyWidth * 0.5f < edge);
    Check("level ground is not a ledge drop", !PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(5, 5), 96f, bodyWidth, true, out _));
    Check("a higher waypoint is not a ledge drop", !PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(5, 4), 96f, bodyWidth, true, out _));
    Check("a gap jump is not a ledge drop", !PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(6, 6), 96f, bodyWidth, true, out _));
    Check("a falling body clears the ledge until it lands", PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(5, 6), 105f, bodyWidth, false, out _));
    Check("a grounded body within reach of the step aims for its centre", !PathSteering.TryLedgeDropX(new TilePoint(4, 5), new TilePoint(5, 6), 104f, bodyWidth, true, out _));

    Check("a wide body held off the centre by the ledge wall has landed", PathSteering.LandedLedgeDrop(new TilePoint(4, 5), new TilePoint(5, 6), edge + 17f, 112f, 34f));
    Check("a wide body on a half block floor has landed", PathSteering.LandedLedgeDrop(new TilePoint(4, 5), new TilePoint(5, 6), edge + 17f, 120f, 34f));
    Check("a body still on the ledge has not landed", !PathSteering.LandedLedgeDrop(new TilePoint(4, 5), new TilePoint(5, 6), edge + 2f, 96f, bodyWidth));

    var up = new TilePoint(4, 4);
    Check("does not jump in the air", !PathSteering.ShouldJump(false, false, 56f, 96f, up, 0.4f));
    Check("jumps when waypoint is above", PathSteering.ShouldJump(true, false, 56f, 96f, up, 0.4f));
    var level = new TilePoint(4, 5);
    Check("does not jump on level ground", !PathSteering.ShouldJump(true, false, 56f, 96f, level, 0.4f));
    Check("jumps when blocked on level ground", PathSteering.ShouldJump(true, true, 56f, 96f, level, 0.4f));
    Check("does not jump when already at waypoint", !PathSteering.ShouldJump(true, true, 72f, 96f, level, 0.4f));

    float jump1 = PathSteering.JumpVelocity(1, 0.4f);
    float jump2 = PathSteering.JumpVelocity(2, 0.4f);
    float jump3 = PathSteering.JumpVelocity(3, 0.4f);
    Check("jump velocity grows with rise", jump1 > 4f && jump2 > jump1 && jump3 > jump2);
    Check("jump velocity clears planned height", jump3 * jump3 / (2f * 0.4f) >= 3f * 16f && jump1 * jump1 / (2f * 0.4f) >= 16f);
    Check("jump velocity clamps", PathSteering.JumpVelocity(0, 0.4f) == jump1 && PathSteering.JumpVelocity(10, 0.4f) <= 8.5f);
    Check("jump velocity handles zero gravity", PathSteering.JumpVelocity(2, 0f) == PathSteering.JumpVelocity(2, 0.4f));
}

// ---------- NavigatorState ----------

{
    var state = new NavigatorState();
    var points = new List<TilePoint> { new(1, 5), new(2, 5), new(3, 4) };
    state.SetPath(points, points[2]);
    Check("state starts on second waypoint", state.Active && state.WaypointIndex == 1 && state.CurrentWaypoint == new TilePoint(2, 5) && state.Goal == new TilePoint(3, 4));
    state.Tick();
    Check("path age advances while active", state.PathAgeTicks == 1);
    Check("advance moves to last waypoint", state.Advance() && state.WaypointIndex == 2 && state.CurrentWaypoint == new TilePoint(3, 4));
    Check("advancing past the end clears path", !state.Advance() && !state.Active && state.Path.Count == 0);

    state.SetPath(points, points[2]);
    state.ClearPath(45);
    Check("clear path sets cooldown", !state.Active && state.CooldownTicks == 45);
    state.Tick();
    Check("cooldown ticks down", state.CooldownTicks == 44);
    for (int i = 0; i < 60; i++)
        state.Tick();
    Check("cooldown reaches zero", state.CooldownTicks == 0);

    state.SetPath(points, points[2]);
    state.ClearPath(10);
    state.ClearPath(3);
    Check("shorter cooldown does not replace longer", state.CooldownTicks == 10);
    state.Reset();
    Check("reset clears everything", !state.Active && state.CooldownTicks == 0 && state.PathAgeTicks == 0 && state.Path.Count == 0);

    var single = new NavigatorState();
    single.SetPath(new List<TilePoint> { new(4, 4) }, new TilePoint(4, 4));
    Check("single point path starts at index zero", single.Active && single.WaypointIndex == 0 && single.CurrentWaypoint == new TilePoint(4, 4));

    var backoff = new NavigatorState();
    backoff.RecordPlanFailure(60, 300);
    Check("first failed plan waits the base cooldown", backoff.FailureCount == 1 && backoff.CooldownTicks == 60 && !backoff.Active);
    backoff.RecordPlanFailure(60, 300);
    Check("second failed plan doubles the cooldown", backoff.FailureCount == 2 && backoff.CooldownTicks == 120);
    backoff.RecordPlanFailure(60, 300);
    Check("third failed plan doubles again", backoff.FailureCount == 3 && backoff.CooldownTicks == 240);
    backoff.RecordPlanFailure(60, 300);
    Check("failed plan cooldown is capped", backoff.FailureCount == 4 && backoff.CooldownTicks == 300);
    backoff.RecordPlanFailure(60, 300);
    Check("repeated failures stay at the cap", backoff.FailureCount == 5 && backoff.CooldownTicks == 300);
    backoff.SetPath(points, points[2]);
    Check("successful plan clears the failure count", backoff.FailureCount == 0 && backoff.Active);
    backoff.RecordPlanFailure(60, 300);
    Check("failure after success starts at base again", backoff.FailureCount == 1 && backoff.CooldownTicks == 60);
    backoff.Reset();
    Check("reset clears failure count", backoff.FailureCount == 0 && backoff.CooldownTicks == 0);
    var clamped = new NavigatorState();
    clamped.RecordPlanFailure(0, 10);
    Check("failure cooldown clamps base to one tick and keeps max", clamped.CooldownTicks == 1);
}

// ---------- EnemyRules ----------

{
    bool Eligible(
        bool active = true,
        int life = 100,
        bool friendly = false,
        bool townNpc = false,
        bool boss = false,
        bool critter = false,
        bool noGravity = false,
        bool noTileCollide = false,
        int aiStyle = EnemyRules.FighterAiStyle,
        bool confused = false,
        bool inLiquid = false,
        bool excluded = false,
        bool immortal = false,
        bool dontTakeDamage = false)
    {
        return EnemyRules.IsEligible(
            active, life, friendly, townNpc, boss, critter, noGravity, noTileCollide, aiStyle, confused, inLiquid,
            excluded, immortal, dontTakeDamage);
    }

    Check("fighter ground enemy is eligible", Eligible());
    Check("inactive enemy is skipped", !Eligible(active: false));
    Check("dead enemy is skipped", !Eligible(life: 0));
    Check("friendly NPC is skipped", !Eligible(friendly: true));
    Check("town NPC is skipped", !Eligible(townNpc: true));
    Check("boss is skipped", !Eligible(boss: true));
    Check("critter is skipped", !Eligible(critter: true));
    Check("flying enemy is skipped", !Eligible(noGravity: true));
    Check("no-collision enemy is skipped", !Eligible(noTileCollide: true));
    Check("custom non-fighter AI is skipped", !Eligible(aiStyle: 1));
    Check("confused enemy is skipped", !Eligible(confused: true));
    Check("enemy in liquid is skipped", !Eligible(inLiquid: true));
    Check("excluded enemy type is skipped", !Eligible(excluded: true));
    Check("immortal enemy is skipped", !Eligible(immortal: true));
    Check("enemy that takes no damage is skipped", !Eligible(dontTakeDamage: true));
}

// ---------- Doors ----------

{
    var doorGrid = FlatGrid();
    FillColumn(doorGrid, 15, 5, 19);
    FillColumn(doorGrid, 15, 17, 19, TileKind.Door);
    var doorSettings = new PathSettings(BodyHeight: 3, MaxJump: 4, MaxFall: 18, GoalRadiusX: 0, GoalRadiusY: 0);
    Check("door cell lets a body through but is not a floor", !doorGrid.Grid.BlocksBody(15, 18) && !doorGrid.Grid.IsFloor(15, 18));
    List<TilePoint> viaDoor = GridPathfinder.FindPath(doorGrid.Grid, new TilePoint(10, 19), new TilePoint(20, 19), doorSettings);
    Check("path runs through a passable door", viaDoor.Count > 0 && viaDoor.Exists(p => p.X == 15) && PathIsValid(doorGrid.Grid, viaDoor, 3));

    FillColumn(doorGrid, 15, 17, 19);
    List<TilePoint> viaWall = GridPathfinder.FindPath(doorGrid.Grid, new TilePoint(10, 19), new TilePoint(20, 19), doorSettings);
    Check("the same door as a wall blocks the path", viaWall.Count == 0);

    Check("an unlisted fighter opens doors", EnemyRules.CanPassClosedDoors(26, false, false));
    Check("a modded fighter type opens doors", EnemyRules.CanPassClosedDoors(5000, false, false));
    Check("a fighter that ignores doors treats them as walls", !EnemyRules.CanPassClosedDoors(47, true, false) && !EnemyRules.CanPassClosedDoors(216, true, false) && !EnemyRules.CanPassClosedDoors(500, true, false));
    Check("a zombie only opens doors in a Blood Moon", !EnemyRules.CanPassClosedDoors(3, false, false) && EnemyRules.CanPassClosedDoors(3, true, false));
    Check("a Blood Moon zombie is still shut out in the for the worthy seed", !EnemyRules.CanPassClosedDoors(3, true, true));
    Check("door ranges are inclusive at both ends", !EnemyRules.CanPassClosedDoors(214, false, false) && !EnemyRules.CanPassClosedDoors(220, false, false) && EnemyRules.CanPassClosedDoors(221, false, false));
}

// ---------- PlanBudget ----------

{
    var budget = new PlanBudget();
    Check("budget allows plans up to the cap in one tick", budget.TryTake(10, 2) && budget.TryTake(10, 2));
    Check("budget refuses plans over the cap in the same tick", !budget.TryTake(10, 2));
    Check("budget resets on the next tick", budget.TryTake(11, 2));
    Check("budget treats a cap below one as one", new PlanBudget().TryTake(1, 0) && !budget.TryTake(11, 0));
}

// ---------- Three-storey house (the capture's lead scene) ----------

{
    const int storeys = 3, floorHeight = 6, width = 30, groundRow = 100;
    int top = floorHeight * storeys + 1;
    var world = new TestTiles(-40, 0, 110, 120);
    // Heights are tiles above the ground floor; a row is groundRow minus the height.
    void Put(int x, int height, TileKind kind) => world.Set(x, groundRow - height, kind);
    for (int x = -40; x < 70; x++)
    {
        for (int row = groundRow; row < 120; row++)
            world.Set(x, row, TileKind.Solid);
    }
    for (int x = -1; x <= width; x++)
    {
        for (int y = 0; y <= top; y++)
        {
            if (x == -1 || x == width || y == top || (y % floorHeight == 0 && y > 0 && y < top))
                Put(x, y, TileKind.Solid);
        }
    }
    for (int floor = 1; floor < storeys; floor++)
    {
        int baseRow = (floor - 1) * floorHeight;
        bool odd = floor % 2 == 1;
        for (int x = odd ? 8 : 1; x <= (odd ? 11 : 4); x++)
            Put(x, floor * floorHeight, TileKind.Empty);
        for (int x = odd ? 3 : 5; x <= (odd ? 5 : 7); x++)
            Put(x, baseRow + 2, TileKind.Platform);
        for (int x = odd ? 8 : 1; x <= (odd ? 11 : 4); x++)
            Put(x, baseRow + 4, TileKind.Platform);
    }
    for (int y = 1; y <= 3; y++)
        Put(-1, y, TileKind.Door);

    // What the game samples for one plan, then the route from the enemy's tile to the player's.
    List<TilePoint> Plan(int enemyX, int playerX, int playerHeight)
    {
        var start = new TilePoint(enemyX, groundRow - 1);
        var goal = new TilePoint(playerX, groundRow - playerHeight);
        (int left, int right, int boundsTop, int bottom) = GridPathfinder.SampleBounds(start.X, start.Y, goal.X, goal.Y, 60);
        var sampled = new PathGrid(left, boundsTop, right - left + 1, bottom - boundsTop + 1, (x, y) => (world.Get(x, y), false));
        return GridPathfinder.FindPath(sampled, start, goal, new PathSettings(3, 4, 18, 1, 1, 3500));
    }

    int playerFeet = floorHeight * (storeys - 1) + 1;
    foreach (int enemyX in new[] { -15, 3, 13, 21, 29 })
    {
        List<TilePoint> route = Plan(enemyX, 13, playerFeet);
        Check($"a zombie at tile {enemyX} routes up three storeys to the top floor", route.Count > 0);
    }
}

// ---------- Live capture grid for the lead three-storey house ----------

{
    string[] lines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "fixtures", "live-three-storey-grid.txt"));
    string originLine = lines.First(line => line.StartsWith("origin="));
    string[] parts = originLine.Split(' ');
    int[] origin = parts[0]["origin=".Length..].Split(',').Select(int.Parse).ToArray();
    int width = int.Parse(parts[1]["width=".Length..]);
    int height = int.Parse(parts[2]["height=".Length..]);
    var liveKinds = new Dictionary<(int, int), TileKind>();
    foreach (string line in lines)
    {
        if (line.StartsWith("#") || line.StartsWith("origin=") || line.StartsWith("chars:"))
            continue;
        int colon = line.IndexOf(':');
        int y = int.Parse(line[..colon]);
        string row = line[(colon + 1)..];
        for (int i = 0; i < row.Length; i++)
        {
            liveKinds[(origin[0] + i, y)] = row[i] switch
            {
                '#' => TileKind.Solid,
                '=' => TileKind.Platform,
                'D' => TileKind.Door,
                _ => TileKind.Empty,
            };
        }
    }

    TileKind LiveKind(int x, int y) => liveKinds.TryGetValue((x, y), out TileKind kind) ? kind : TileKind.Solid;
    var liveStart = new TilePoint(2099, 206);
    var liveGoal = new TilePoint(2099, 194);
    var liveSettings = new PathSettings(3, 4, 18, 1, 1, 3500);
    (int left, int right, int top, int bottom) = GridPathfinder.SampleBounds(liveStart.X, liveStart.Y, liveGoal.X, liveGoal.Y, 60);
    Check("live house plan samples the full search range around the upper stair", left == 2039 && right == 2159 && top == 180 && bottom == 230);
    Check("live capture grid dimensions match the sampled bounds", origin[0] == left && origin[1] == top && width == right - left + 1 && height == bottom - top + 1);

    var liveGrid = new PathGrid(left, top, width, height, (x, y) => (LiveKind(x, y), false));
    bool liveStartFound = GridPathfinder.TryFindStand(liveGrid, liveStart.X, liveStart.Y, 3, 4, out TilePoint foundStart);
    bool liveGoalFound = GridPathfinder.TryFindStand(liveGrid, liveGoal.X, liveGoal.Y, 3, 8, out TilePoint foundGoal);
    Check("live house start and goal resolve to stand cells", liveStartFound && foundStart == liveStart && liveGoalFound && foundGoal == liveGoal);
    List<TilePoint> liveRoute = GridPathfinder.FindPath(liveGrid, foundStart, foundGoal, liveSettings);
    Check("live house plan routes from the ground floor to the top floor", liveRoute.Count > 0 && liveRoute[0] == liveStart && Math.Abs(liveRoute[^1].X - liveGoal.X) <= 1 && Math.Abs(liveRoute[^1].Y - liveGoal.Y) <= 1);

    int clippedLeft = Math.Min(liveStart.X, liveGoal.X) - 8;
    int clippedRight = Math.Max(liveStart.X, liveGoal.X) + 8;
    var clippedGrid = new PathGrid(clippedLeft, top, clippedRight - clippedLeft + 1, height, (x, y) => (LiveKind(x, y), false));
    GridPathfinder.TryFindStand(clippedGrid, liveStart.X, liveStart.Y, 3, 4, out TilePoint clippedStart);
    GridPathfinder.TryFindStand(clippedGrid, liveGoal.X, liveGoal.Y, 3, 8, out TilePoint clippedGoal);
    List<TilePoint> clippedRoute = GridPathfinder.FindPath(clippedGrid, clippedStart, clippedGoal, liveSettings);
    Check("an eight tile sample clips the upper stair and reproduces the failed plan", clippedRoute.Count == 0);
}

{
    var totems = new List<TilePoint> { new(40, 20), new(10, 20), new(25, 5) };
    Check("the nearest totem in range is picked", LureRules.Nearest(totems, 12, 20, 60) == 1);
    Check("a totem out of range is ignored", LureRules.Nearest(totems, 100, 20, 30) == -1);
    Check("no totems pick nothing", LureRules.Nearest(new List<TilePoint>(), 0, 0, 60) == -1);
    Check("a far player leaves the totem as the goal", LureRules.PrefersTotem(30f, false));
    Check("a player within 10 tiles outbids a totem", !LureRules.PrefersTotem(LureRules.PlayerOverrideTiles, false));
    Check("an enemy that lost interest ignores totems", !LureRules.PrefersTotem(30f, true));
    Check("standing within two tiles of the totem counts as arrived", LureRules.HasArrived(12, 20, new TilePoint(10, 20)));
    Check("standing three tiles away has not arrived", !LureRules.HasArrived(13, 20, new TilePoint(10, 20)));
    Check("standing on another floor has not arrived", !LureRules.HasArrived(10, 12, new TilePoint(10, 20)));

    var hold = new LureHold();
    bool holdsUntilDue = true;
    for (int i = 0; i < LureRules.HoldTicks - 1; i++)
        holdsUntilDue &= hold.Hold();
    Check("an enemy holds at a totem for six seconds", holdsUntilDue && !hold.Hold());
    Check("after holding it ignores totems", hold.Ignoring);
    for (int i = 0; i < LureRules.IgnoreTicks; i++)
        hold.Tick();
    Check("the ignore period ends", !hold.Ignoring);
    hold.GiveUp();
    Check("an enemy with no route to a totem goes back to the player", hold.Ignoring);
    for (int i = 0; i < LureRules.UnreachableIgnoreTicks; i++)
        hold.Tick();
    Check("the unreachable period ends", !hold.Ignoring);
    hold.Hold();
    hold.Release();
    bool restarted = true;
    for (int i = 0; i < LureRules.HoldTicks - 1; i++)
        restarted &= hold.Hold();
    Check("releasing restarts the hold", restarted);
}

Console.WriteLine();
Console.WriteLine(failures == 0 ? $"All {passes} checks passed." : $"{failures} check(s) failed, {passes} passed.");
return failures == 0 ? 0 : 1;

/// <summary>A test-side tile array; Grid hands the planner a fresh lazily read PathGrid over it.</summary>
sealed class TestTiles(int originX, int originY, int width, int height)
{
    private readonly TileKind[] kinds = new TileKind[width * height];
    private readonly bool[] hazards = new bool[width * height];

    public PathGrid Grid => new(originX, originY, width, height, (x, y) => (Get(x, y), Hazard(x, y)));

    public TileKind Get(int x, int y) => Index(x, y) is int i ? kinds[i] : TileKind.Solid;

    public void Set(int x, int y, TileKind kind)
    {
        if (Index(x, y) is int i)
            kinds[i] = kind;
    }

    public void SetHazard(int x, int y, bool hazard)
    {
        if (Index(x, y) is int i)
            hazards[i] = hazard;
    }

    private bool Hazard(int x, int y) => Index(x, y) is int i && hazards[i];

    private int? Index(int x, int y)
    {
        int localX = x - originX;
        int localY = y - originY;
        return (uint)localX < (uint)width && (uint)localY < (uint)height ? localY * width + localX : null;
    }
}
