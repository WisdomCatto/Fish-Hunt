using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Builds a level out of four kinds of rooms:
///
///   START      exactly 1. Where the player spawns.
///   MAIN       as many as "Main Room Count". The big rooms.
///   CONNECTION small rooms/corridors. Every link (start-to-main or
///              main-to-main) is made of 1 to 2 of them (adjustable).
///              A connection room with several Exits can branch: its spare
///              Exits can lead to further main rooms (or the end room).
///   END        exactly 1. Where the level ends. It is only placed after a
///              main room that is at least "Min Main Rooms Before End" main
///              rooms away from the start, so the player always walks through
///              at least that many main rooms first.
///
/// Rooms are joined by the Exit of one room and the Entrance of the next. They
/// are only ever turned in flat 90 degree steps and never overlap.
/// </summary>
public class RoomChainGenerator : MonoBehaviour
{
    public enum PlaneNormal { X = 0, Z = 2 }

    public enum RoomType { Start, Connection, Main, End }

    [Header("Room Prefabs")]
    [Tooltip("The start room (exactly one is built). Needs Exit markers and the " +
             "Player Spawn marker. It doesn't need an Entrance.")]
    [FormerlySerializedAs("startingRoomPrefab")]
    public GameObject startRoomPrefab;

    [Tooltip("The main rooms. One is picked at random for each main room. Each " +
             "needs an Entrance and at least one Exit.")]
    [FormerlySerializedAs("roomPrefabs")]
    public GameObject[] mainRoomPrefabs;

    [Tooltip("The connection rooms (corridors) placed between rooms. Each needs " +
             "an Entrance and at least one Exit.")]
    public GameObject[] connectionRoomPrefabs;

    [Tooltip("The end room (exactly one is built). Needs an Entrance.")]
    public GameObject endRoomPrefab;

    [Header("Level Layout")]
    [Tooltip("How many main rooms are built.")]
    [FormerlySerializedAs("numberOfRooms")]
    [Min(1)]
    public int mainRoomCount = 4;

    [Tooltip("Fewest connection rooms between two linked rooms.")]
    [Min(1)]
    public int minConnectionRooms = 1;

    [Tooltip("Most connection rooms between two linked rooms.")]
    [Min(1)]
    public int maxConnectionRooms = 2;

    [Tooltip("The end room is placed after a main room that is at least this many " +
             "main rooms away from the start room (start > main > main > END = 2).")]
    [Min(0)]
    public int minMainRoomsBeforeEnd = 2;

    [Tooltip("If a layout doesn't fit, the whole level is rebuilt up to this many times.")]
    [Min(1)]
    public int maxGenerationAttempts = 20;

    [Tooltip("How many times one link (connection rooms + the room after them) is " +
             "retried before the generator tries a different exit.")]
    [Min(1)]
    public int chainAttempts = 15;

    public Vector3 startPosition = Vector3.zero;

    [Header("Connection Branching")]
    [Tooltip("Lets a connection room that has more than one Exit lead to several " +
             "rooms. Its spare Exits can start new links to main rooms (or the end room).")]
    public bool allowConnectionBranching = true;

    [Tooltip("Chance (0-1) that a new main room is first tried from a spare Exit of a " +
             "connection room, instead of from the start/main rooms.")]
    [Range(0f, 1f)]
    public float connectionBranchChance = 0.5f;

    [Tooltip("Extra connection rooms placed after a branching connection room, before " +
             "the next main room. 0 = the main room attaches directly.")]
    [Min(0)]
    public int minExtraConnections = 0;

    [Min(0)]
    public int maxExtraConnections = 1;

    [Header("Plane")]
    [Tooltip("The axis pointing out of your 2D layout. Z = rooms laid out in XY. " +
             "X = rooms laid out in YZ. The Y rotation is never changed.")]
    public PlaneNormal planeNormal = PlaneNormal.Z;

    [Tooltip("After the map is built, the whole map is turned by this rotation around " +
             "Start Position. (-90, 0, 0) lays a map built in the XY plane flat on the " +
             "ground. Use (90, 0, 0) if it comes out the wrong way round, or (0, 0, 0) " +
             "to leave the map as built.")]
    public Vector3 dungeonRotation = new Vector3(-90f, 0f, 0f);

    [Header("Player Spawn")]
    [Tooltip("The player to move onto the spawn marker. If empty, the object tagged " +
             "Player (or named Player) is used.")]
    public Transform player;

    [Tooltip("Name of the spawn marker object inside the start room (case and spaces ignored).")]
    public string playerSpawnName = "Player Spawn";

    [Tooltip("Extra height above the marker so the player doesn't spawn inside the floor.")]
    public float spawnHeightOffset = 0.5f;

    [Header("Enemies")]
    [Tooltip("Enemies that can appear. Drag the prefab from the Project window.")]
    public GameObject[] enemyPrefabs;

    [Tooltip("The start room never spawns enemies.")]
    public bool skipStartRoom = true;

    [Tooltip("How far inside a room the player must be before its enemies spawn. " +
             "Negative = they spawn before the player enters.")]
    public float enterMargin = 0.5f;

    [Tooltip("Enemies also spawn when the player gets within this distance of an " +
             "'Enemy spawn' marker. Set to 0 to turn this off.")]
    public float enemyTriggerDistance = 8f;

    [Tooltip("Height above the marker where enemies appear.")]
    public float enemySpawnHeightOffset = 0.5f;

    [Header("Placement")]
    [Tooltip("Add a Mesh Collider to every room mesh that has none yet.")]
    public bool addMeshColliders = true;

    [Tooltip("Allow 90 degree turns around the plane's normal axis so the Entrance " +
             "can face the Exit. Untick to only reposition rooms, never turn them.")]
    public bool allowFlatTurns = true;

    [Tooltip("Keep every room at the same depth along the plane's normal axis " +
             "as the start room.")]
    public bool keepOnSamePlane = true;

    [Tooltip("Slide each new room along the door direction until its doorway wall " +
             "touches the doorway wall of the room it connects to.")]
    public bool snapDoorFaces = true;

    [Tooltip("Rooms may overlap by up to this many units (wall thickness). " +
             "Raise if valid rooms get rejected, lower if rooms still overlap.")]
    public float overlapPadding = 0.3f;

    [Header("Debug")]
    public bool verboseLog = true;

    /// <summary>The end room of the generated level (null if it wasn't built).</summary>
    public Transform EndRoom { get; private set; }

    // ------------------------------------------------------------------
    // Internal data
    // ------------------------------------------------------------------

    private class PlacedRoom
    {
        public Transform root;
        public RoomType type;

        // How many main rooms lie between this room and the start room,
        // counting this room itself if it is a main room.
        public int mainDepth;

        public Transform entrance;
        public List<Transform> freeExits = new List<Transform>();

        // What this room was attached to (so a failed link can be undone).
        public PlacedRoom parent;
        public Transform parentExit;
    }

    private struct ExitPair
    {
        public PlacedRoom room;
        public Transform exit;
    }

    private static readonly float[] turnAngles = { 0f, 90f, 180f, 270f };

    private readonly List<PlacedRoom> placedRooms = new List<PlacedRoom>();
    private readonly HashSet<string> warnedPrefabs = new HashSet<string>();

    private int normalIdx;   // axis out of the plane
    private int axisA;       // first in-plane axis
    private int axisB;       // second in-plane axis
    private Vector3 normalVec;
    private Vector3 dirA;
    private Vector3 dirB;
    private float planeLevel;

    private string failReason = "";
    private Transform resolvedPlayer;

    // Kept so a rebuild (e.g. from NextLevelTrigger) can remove the old level.
    private GameObject generatedRoot;
    private GameObject enemyContainer;

    private void Start()
    {
        GenerateDungeon();
    }

    private void SetupPlane()
    {
        normalIdx = (int)planeNormal;
        axisA = (normalIdx + 1) % 3;
        axisB = (normalIdx + 2) % 3;

        normalVec = AxisVector(normalIdx);
        dirA = AxisVector(axisA);
        dirB = AxisVector(axisB);
    }

    private static Vector3 AxisVector(int index)
    {
        Vector3 v = Vector3.zero;
        v[index] = 1f;
        return v;
    }

    // ------------------------------------------------------------------
    // Generation
    // ------------------------------------------------------------------

    public void GenerateDungeon()
    {
        SetupPlane();
        CleanupPreviousLevel();
        ClearGenerated();

        if (!ValidateSetup())
            return;

        bool success = false;
        int attemptsUsed = 0;

        for (int attempt = 1; attempt <= maxGenerationAttempts; attempt++)
        {
            attemptsUsed = attempt;
            ClearGenerated();

            if (BuildLayout())
            {
                success = true;
                break;
            }

            if (verboseLog)
                Debug.Log("Layout attempt " + attempt + " didn't fit (" + failReason +
                    "). Trying again...");
        }

        if (success)
        {
            if (verboseLog)
                Debug.Log("Level built on attempt " + attemptsUsed + ": " +
                    Count(RoomType.Start) + " start, " + Count(RoomType.Main) +
                    " main, " + Count(RoomType.Connection) + " connection, " +
                    Count(RoomType.End) + " end room.");
        }
        else
        {
            Debug.LogError("Could not build a complete level after " +
                maxGenerationAttempts + " attempts (last problem: " + failReason +
                "). What was built is kept so you can look at it. Try more " +
                "Max Generation Attempts, more room variety (especially rooms " +
                "with several Exits), or a smaller Overlap Padding.");
        }

        ParentAndOrientDungeon();
        SpawnPlayer();
        SetupEnemyTriggers();
    }

    // Removes the previous level's root and enemies so a rebuild starts clean.
    // SetActive(false) first: Destroy only happens at the end of the frame, but
    // deactivating removes the old colliders immediately.
    private void CleanupPreviousLevel()
    {
        if (generatedRoot != null)
        {
            generatedRoot.SetActive(false);
            Destroy(generatedRoot);
            generatedRoot = null;
        }

        if (enemyContainer != null)
        {
            enemyContainer.SetActive(false);
            Destroy(enemyContainer);
            enemyContainer = null;
        }
    }

    private bool ValidateSetup()
    {
        bool ok = true;

        if (startRoomPrefab == null)
        {
            Debug.LogError("Start Room Prefab is not assigned!");
            ok = false;
        }

        if (!HasAnyPrefab(mainRoomPrefabs))
        {
            Debug.LogError("Main Room Prefabs is empty!");
            ok = false;
        }

        if (!HasAnyPrefab(connectionRoomPrefabs))
        {
            Debug.LogError("Connection Room Prefabs is empty! Every link between " +
                "rooms needs connection rooms.");
            ok = false;
        }

        if (endRoomPrefab == null)
        {
            Debug.LogError("End Room Prefab is not assigned!");
            ok = false;
        }

        if (maxConnectionRooms < minConnectionRooms)
        {
            Debug.LogWarning("Max Connection Rooms is lower than Min Connection " +
                "Rooms. Using " + minConnectionRooms + " for both.");
            maxConnectionRooms = minConnectionRooms;
        }

        if (maxExtraConnections < minExtraConnections)
        {
            Debug.LogWarning("Max Extra Connections is lower than Min Extra " +
                "Connections. Using " + minExtraConnections + " for both.");
            maxExtraConnections = minExtraConnections;
        }

        if (mainRoomCount < minMainRoomsBeforeEnd)
        {
            Debug.LogWarning("Main Room Count (" + mainRoomCount + ") is lower than " +
                "Min Main Rooms Before End (" + minMainRoomsBeforeEnd + "). Building " +
                minMainRoomsBeforeEnd + " main rooms so the end room can be placed.");
            mainRoomCount = minMainRoomsBeforeEnd;
        }

        return ok;
    }

    private bool HasAnyPrefab(GameObject[] prefabs)
    {
        if (prefabs == null)
            return false;

        foreach (GameObject p in prefabs)
        {
            if (p != null)
                return true;
        }

        return false;
    }

    // Removes everything built by a previous attempt.
    private void ClearGenerated()
    {
        foreach (PlacedRoom room in placedRooms)
        {
            if (room.root != null)
                Destroy(room.root.gameObject);
        }

        placedRooms.Clear();
        EndRoom = null;
    }

    private bool BuildLayout()
    {
        failReason = "";

        PlacedRoom start = PlaceStartRoom();
        if (start == null)
            return false;

        // The first rooms are chained one after another so a long enough path
        // exists for the end room. After that, main rooms branch off anywhere
        // (including from spare exits of connection rooms).
        PlacedRoom previousMain = null;

        for (int i = 0; i < mainRoomCount; i++)
        {
            PlacedRoom onlyHub = null;

            if (i < minMainRoomsBeforeEnd)
                onlyHub = previousMain != null ? previousMain : start;

            PlacedRoom main = PlaceMainRoom(onlyHub);

            if (main == null)
            {
                failReason = "main room " + (i + 1) + " of " + mainRoomCount +
                    " didn't fit";
                return false;
            }

            previousMain = main;
        }

        if (!PlaceEndRoom())
        {
            failReason = "the end room didn't fit";
            return false;
        }

        return true;
    }

    private PlacedRoom PlaceStartRoom()
    {
        GameObject startObject = Instantiate(
            startRoomPrefab,
            startPosition,
            startRoomPrefab.transform.rotation);

        PlacedRoom start = new PlacedRoom();
        start.root = startObject.transform;
        start.type = RoomType.Start;
        start.mainDepth = 0;

        placedRooms.Add(start);

        planeLevel = TryGetBounds(start.root, out Bounds startBounds)
            ? startBounds.min[normalIdx]
            : start.root.position[normalIdx];

        AddExits(start);

        if (start.freeExits.Count == 0)
        {
            failReason = "the start room has no Exit markers (objects named " +
                "Exit, Exit1, Exit2...)";
            return null;
        }

        return start;
    }

    // Builds one main room. It grows from a free exit of the start room, a main
    // room, or (if branching is on) a spare exit of a connection room.
    // 'onlyHub' limits which room it may grow from (null = anywhere).
    private PlacedRoom PlaceMainRoom(PlacedRoom onlyHub)
    {
        List<ExitPair> hubPairs = new List<ExitPair>();
        List<ExitPair> branchPairs = new List<ExitPair>();

        foreach (PlacedRoom room in placedRooms)
        {
            bool isHub = room.type == RoomType.Start || room.type == RoomType.Main;
            bool isBranch = allowConnectionBranching && room.type == RoomType.Connection;

            if (!isHub && !isBranch)
                continue;

            // While the guaranteed start > main > main path is built, only grow
            // from the newest main room (or connection rooms that belong to it).
            if (onlyHub != null)
            {
                if (isHub && room != onlyHub)
                    continue;

                if (isBranch && !DescendsFrom(room, onlyHub))
                    continue;
            }

            List<ExitPair> target = isHub ? hubPairs : branchPairs;

            foreach (Transform exit in room.freeExits)
                target.Add(new ExitPair { room = room, exit = exit });
        }

        Shuffle(hubPairs);
        Shuffle(branchPairs);

        // Sometimes try the connection rooms' spare exits first so branching
        // actually shows up. The other group is still the fallback.
        List<ExitPair> ordered = new List<ExitPair>();

        if (branchPairs.Count > 0 && Random.value < connectionBranchChance)
        {
            ordered.AddRange(branchPairs);
            ordered.AddRange(hubPairs);
        }
        else
        {
            ordered.AddRange(hubPairs);
            ordered.AddRange(branchPairs);
        }

        foreach (ExitPair pair in ordered)
        {
            bool fromConnection = pair.room.type == RoomType.Connection;

            int minConn = fromConnection ? minExtraConnections : minConnectionRooms;
            int maxConn = fromConnection ? maxExtraConnections : maxConnectionRooms;

            PlacedRoom result;

            if (TryBuildChain(pair.room, pair.exit, mainRoomPrefabs, RoomType.Main,
                    minConn, maxConn, out result))
            {
                if (verboseLog && fromConnection)
                    Debug.Log("Main room '" + result.root.name +
                        "' branches off connection room '" + pair.room.root.name + "'.",
                        result.root);

                return result;
            }
        }

        return null;
    }

    // True if 'room' sits in a chain of connection rooms that started at 'hub'.
    private bool DescendsFrom(PlacedRoom room, PlacedRoom hub)
    {
        PlacedRoom current = room.parent;

        while (current != null)
        {
            if (current == hub)
                return true;

            if (current.type != RoomType.Connection)
                return false;

            current = current.parent;
        }

        return false;
    }

    // Builds the end room, only from a room that is far enough from the start.
    private bool PlaceEndRoom()
    {
        List<ExitPair> pairs = new List<ExitPair>();

        foreach (PlacedRoom room in placedRooms)
        {
            bool farEnoughMain = room.type == RoomType.Main &&
                                 room.mainDepth >= minMainRoomsBeforeEnd;

            bool startAllowed = room.type == RoomType.Start &&
                                minMainRoomsBeforeEnd <= 0;

            // A spare exit of a connection room counts too, as long as it lies
            // far enough from the start (connection rooms inherit their parent's depth).
            bool branchAllowed = allowConnectionBranching &&
                                 room.type == RoomType.Connection &&
                                 room.mainDepth >= minMainRoomsBeforeEnd;

            if (!farEnoughMain && !startAllowed && !branchAllowed)
                continue;

            foreach (Transform exit in room.freeExits)
                pairs.Add(new ExitPair { room = room, exit = exit });
        }

        Shuffle(pairs);

        GameObject[] endPool = new GameObject[] { endRoomPrefab };

        foreach (ExitPair pair in pairs)
        {
            bool fromConnection = pair.room.type == RoomType.Connection;

            // From a connection room the end room attaches directly.
            int minConn = fromConnection ? 0 : minConnectionRooms;
            int maxConn = fromConnection ? 0 : maxConnectionRooms;

            PlacedRoom end;

            if (TryBuildChain(pair.room, pair.exit, endPool, RoomType.End,
                    minConn, maxConn, out end))
            {
                EndRoom = end.root;
                return true;
            }
        }

        return false;
    }

    // Builds a link: 'minConnections' to 'maxConnections' connection rooms
    // starting at 'hubExit', then one room of 'finalType' after them. If any
    // part doesn't fit, everything built for this link is removed again and a
    // new random link is tried.
    private bool TryBuildChain(
        PlacedRoom hub,
        Transform hubExit,
        GameObject[] finalPool,
        RoomType finalType,
        int minConnections,
        int maxConnections,
        out PlacedRoom finalRoom)
    {
        finalRoom = null;

        for (int attempt = 0; attempt < chainAttempts; attempt++)
        {
            int connectionCount = Random.Range(minConnections,
                Mathf.Max(minConnections, maxConnections) + 1);

            List<PlacedRoom> chain = new List<PlacedRoom>();
            PlacedRoom current = hub;
            Transform currentExit = hubExit;
            bool ok = true;

            for (int i = 0; i < connectionCount; i++)
            {
                PlacedRoom connection = TryPlaceRoom(
                    connectionRoomPrefabs, current, currentExit, RoomType.Connection);

                if (connection == null)
                {
                    ok = false;
                    break;
                }

                chain.Add(connection);

                if (connection.freeExits.Count == 0)
                {
                    ok = false;
                    break;
                }

                current = connection;
                currentExit = connection.freeExits[Random.Range(0, connection.freeExits.Count)];
            }

            if (ok)
            {
                PlacedRoom last = TryPlaceRoom(finalPool, current, currentExit, finalType);

                if (last != null)
                {
                    finalRoom = last;
                    return true;
                }
            }

            // Undo this attempt, newest room first.
            for (int i = chain.Count - 1; i >= 0; i--)
                RemoveRoom(chain[i]);
        }

        return false;
    }

    private void RemoveRoom(PlacedRoom room)
    {
        placedRooms.Remove(room);

        // Give the exit it was attached to back to its parent.
        if (room.parent != null && room.parentExit != null &&
            !room.parent.freeExits.Contains(room.parentExit))
        {
            room.parent.freeExits.Add(room.parentExit);
        }

        if (room.root != null)
            Destroy(room.root.gameObject);
    }

    // Places one room (picked from 'pool') so its Entrance meets 'parentExit'.
    // Returns null if no room in the pool fits.
    private PlacedRoom TryPlaceRoom(
        GameObject[] pool,
        PlacedRoom parent,
        Transform parentExit,
        RoomType type)
    {
        Vector3 exitDir = GetDoorDirection(parentExit, parent.root);
        if (exitDir == Vector3.zero)
            return null;

        // The new room's Entrance has to face the opposite way.
        Vector3 neededEntranceDir = -exitDir;

        List<GameObject> candidates = new List<GameObject>(pool);
        Shuffle(candidates);

        foreach (GameObject prefab in candidates)
        {
            if (prefab == null)
                continue;

            GameObject newRoom = Instantiate(
                prefab, Vector3.zero, prefab.transform.rotation);

            Transform entrance = FindEntrance(newRoom.transform);
            if (entrance == null)
            {
                WarnOnce(prefab, "has no Entrance marker, so it can't be used as a " +
                    type + " room.");
                Destroy(newRoom);
                continue;
            }

            bool placed = false;

            foreach (float turn in turnAngles)
            {
                if (!allowFlatTurns && turn != 0f)
                    break;

                // Start from the prefab's own rotation, then add the turn to
                // the plane normal's angle only (Z, or X). Y is never touched.
                Vector3 euler = prefab.transform.eulerAngles;
                euler[normalIdx] += turn;

                newRoom.transform.SetPositionAndRotation(
                    Vector3.zero, Quaternion.Euler(euler));

                // Does the Entrance face the Exit in this turn?
                if (GetDoorDirection(entrance, newRoom.transform) != neededEntranceDir)
                    continue;

                // 1) Put the Entrance on the Exit (inside the plane only).
                Vector3 offset = parentExit.position - entrance.position;
                offset[normalIdx] = 0f;
                newRoom.transform.position += offset;

                // 2) Slide along the door direction so the doorway walls touch.
                if (snapDoorFaces &&
                    TryGetBounds(parent.root, out Bounds parentBounds) &&
                    TryGetBounds(newRoom.transform, out Bounds newBounds))
                {
                    float parentFace = FaceCoordinate(parentBounds, exitDir);
                    float newNearFace = FaceCoordinate(newBounds, neededEntranceDir);

                    newRoom.transform.position +=
                        exitDir * (parentFace - newNearFace);
                }

                // 3) Same depth as the start room.
                if (keepOnSamePlane &&
                    TryGetBounds(newRoom.transform, out Bounds planeBounds))
                {
                    newRoom.transform.position +=
                        normalVec * (planeLevel - planeBounds.min[normalIdx]);
                }

                // 4) Reject if it runs into an existing room.
                if (OverlapsExistingRooms(newRoom.transform))
                    continue;

                placed = true;
                break;
            }

            if (!placed)
            {
                Destroy(newRoom);
                continue;
            }

            PlacedRoom room = new PlacedRoom();
            room.root = newRoom.transform;
            room.type = type;
            room.mainDepth = parent.mainDepth + (type == RoomType.Main ? 1 : 0);
            room.entrance = entrance;
            room.parent = parent;
            room.parentExit = parentExit;

            // Nothing grows out of the end room.
            if (type != RoomType.End)
                AddExits(room);

            // The exit it was attached to is used up now.
            parent.freeExits.Remove(parentExit);

            placedRooms.Add(room);
            return room;
        }

        return null;
    }

    private int Count(RoomType type)
    {
        int count = 0;

        foreach (PlacedRoom room in placedRooms)
        {
            if (room.type == type)
                count++;
        }

        return count;
    }

    private void WarnOnce(GameObject prefab, string message)
    {
        if (warnedPrefabs.Add(prefab.name))
            Debug.LogError(prefab.name + " " + message, prefab);
    }

    // ------------------------------------------------------------------
    // After generation
    // ------------------------------------------------------------------

    private void ParentAndOrientDungeon()
    {
        GameObject root = new GameObject("Generated Dungeon");
        generatedRoot = root;
        root.transform.position = startPosition;

        foreach (PlacedRoom room in placedRooms)
        {
            if (addMeshColliders)
                EnsureColliders(room.root);

            room.root.SetParent(root.transform, true);
        }

        root.transform.rotation = Quaternion.Euler(dungeonRotation);
    }

    // Adds a RoomEnemyTrigger to every room so enemies appear when the player
    // walks in or gets close.
    private void SetupEnemyTriggers()
    {
        bool hasPrefab = false;

        if (enemyPrefabs != null)
        {
            foreach (GameObject candidate in enemyPrefabs)
            {
                if (candidate != null)
                {
                    hasPrefab = true;
                    break;
                }
            }
        }

        if (!hasPrefab)
        {
            Debug.LogWarning("Enemy Prefabs has no prefab in it (the list is empty, " +
                "or its slots say 'None'), so no enemies will spawn. Drag the " +
                "piranha prefab into a slot.");
            return;
        }

        if (resolvedPlayer == null)
        {
            Debug.LogWarning("No player found, so enemy triggers were not set up.");
            return;
        }

        GameObject container = new GameObject("Spawned Enemies");
        enemyContainer = container;

        int rooms = 0;
        int markers = 0;

        for (int i = 0; i < placedRooms.Count; i++)
        {
            if (i == 0 && skipStartRoom)
                continue;

            RoomEnemyTrigger trigger =
                placedRooms[i].root.gameObject.AddComponent<RoomEnemyTrigger>();

            trigger.Setup(
                resolvedPlayer,
                enemyPrefabs,
                container.transform,
                enterMargin,
                enemyTriggerDistance,
                enemySpawnHeightOffset,
                verboseLog);

            if (trigger.MarkerCount > 0)
            {
                rooms++;
                markers += trigger.MarkerCount;
            }
        }

        if (verboseLog)
        {
            Debug.Log("Enemy triggers ready: " + rooms + " room(s) with " + markers +
                " 'Enemy spawn' marker(s). Enemies appear when the player " +
                "gets close.");
        }

        if (markers == 0)
        {
            Debug.LogWarning("None of the generated rooms (except the start room) " +
                "has an 'Enemy spawn' marker, so no enemies can spawn. Check the " +
                "marker names inside the room prefab assets.");
        }
    }

    // Moves the player onto the spawn marker.
    private void SpawnPlayer()
    {
        Transform p = player;

        if (p == null)
        {
            GameObject found = null;

            try { found = GameObject.FindGameObjectWithTag("Player"); }
            catch (UnityException) { } // the "Player" tag doesn't exist

            if (found == null)
                found = GameObject.Find("Player");

            if (found != null)
                p = found.transform;
        }

        if (p == null)
        {
            Debug.LogWarning("No player found. Assign one to the Player field.");
            return;
        }

        resolvedPlayer = p;

        Transform marker = FindMarker(playerSpawnName, out Transform markerRoom);
        if (marker == null)
        {
            Debug.LogWarning("No marker named '" + playerSpawnName +
                "' found in the generated rooms.");
            return;
        }

        // Click these Console messages to highlight the marker in the Hierarchy.
        if (placedRooms.Count > 0 && markerRoom != placedRooms[0].root)
        {
            Debug.LogWarning(
                "The start room has no '" + playerSpawnName + "' marker, so the " +
                "player was sent to the one in " + markerRoom.name + ". Make sure " +
                "Start Room Prefab is the room that holds the marker, and that the " +
                "marker is inside the prefab asset itself, not only in the scene copy.",
                marker);
        }
        else if (verboseLog)
        {
            Debug.Log("Player teleported to the start room's '" +
                marker.name + "'.", marker);
        }

        Vector3 spawnPosition = marker.position + Vector3.up * spawnHeightOffset;

        // A CharacterController would undo a direct position change, so
        // switch it off for the move.
        CharacterController controller = p.GetComponent<CharacterController>();
        if (controller != null)
            controller.enabled = false;

        p.position = spawnPosition;

        Rigidbody body = p.GetComponent<Rigidbody>();
        if (body != null)
            body.position = spawnPosition;

        if (controller != null)
            controller.enabled = true;

        Physics.SyncTransforms();
    }

    // Gives every mesh in the room a Mesh Collider if it has none.
    private void EnsureColliders(Transform room)
    {
        foreach (MeshFilter filter in room.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null)
                continue;

            if (filter.GetComponent<Collider>() != null)
                continue;

            MeshCollider meshCollider = filter.gameObject.AddComponent<MeshCollider>();
            meshCollider.sharedMesh = filter.sharedMesh;
        }
    }

    // Searches the start room first, then the other rooms in the order placed,
    // and reports which room the marker was found in.
    private Transform FindMarker(string markerName, out Transform markerRoom)
    {
        string wanted = markerName.Replace(" ", "");

        foreach (PlacedRoom room in placedRooms)
        {
            foreach (Transform t in room.root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Replace(" ", "").Equals(
                    wanted, System.StringComparison.OrdinalIgnoreCase))
                {
                    markerRoom = room.root;
                    return t;
                }
            }
        }

        markerRoom = null;
        return null;
    }

    // ------------------------------------------------------------------
    // Geometry helpers
    // ------------------------------------------------------------------

    // Position of a bounding-box face along an in-plane cardinal direction.
    private float FaceCoordinate(Bounds b, Vector3 dir)
    {
        int idx = Mathf.Abs(dir[axisA]) > 0.5f ? axisA : axisB;
        return dir[idx] > 0f ? b.max[idx] : b.min[idx];
    }

    private bool OverlapsExistingRooms(Transform newRoom)
    {
        MeshRenderer[] newRenderers =
            newRoom.GetComponentsInChildren<MeshRenderer>(true);

        foreach (PlacedRoom existing in placedRooms)
        {
            MeshRenderer[] oldRenderers =
                existing.root.GetComponentsInChildren<MeshRenderer>(true);

            foreach (MeshRenderer a in newRenderers)
            {
                foreach (MeshRenderer b in oldRenderers)
                {
                    if (BoundsOverlapInPlane(a.bounds, b.bounds))
                        return true;
                }
            }
        }

        return false;
    }

    private bool BoundsOverlapInPlane(Bounds a, Bounds b)
    {
        float overlapA = Mathf.Min(a.max[axisA], b.max[axisA]) -
                         Mathf.Max(a.min[axisA], b.min[axisA]);
        float overlapB = Mathf.Min(a.max[axisB], b.max[axisB]) -
                         Mathf.Max(a.min[axisB], b.min[axisB]);

        return overlapA > overlapPadding && overlapB > overlapPadding;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    private bool TryGetBounds(Transform room, out Bounds bounds)
    {
        MeshRenderer[] renderers = room.GetComponentsInChildren<MeshRenderer>(true);

        if (renderers.Length == 0)
        {
            bounds = new Bounds();
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        return true;
    }

    private Transform FindEntrance(Transform room)
    {
        foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.Equals("Entrance",
                System.StringComparison.OrdinalIgnoreCase))
                return t;
        }
        return null;
    }

    // Fills in the room's free exits: every Exit marker except its Entrance.
    private void AddExits(PlacedRoom room)
    {
        foreach (Transform t in room.root.GetComponentsInChildren<Transform>(true))
        {
            if (t == room.entrance)
                continue;

            if (IsExitName(t.name))
                room.freeExits.Add(t);
        }
    }

    private bool IsExitName(string markerName)
    {
        if (markerName.Equals("Exit",
            System.StringComparison.OrdinalIgnoreCase))
            return true;

        // Accepts Exit1, Exit2, Exit3, ...
        if (markerName.StartsWith("Exit",
            System.StringComparison.OrdinalIgnoreCase))
        {
            string suffix = markerName.Substring(4);
            return suffix.Length > 0 && int.TryParse(suffix, out _);
        }

        return false;
    }

    /// <summary>
    /// Outward-facing direction of a doorway marker inside the plane: the door
    /// faces out of whichever side of its room's bounding box it is closest to.
    /// </summary>
    private Vector3 GetDoorDirection(Transform marker, Transform room)
    {
        if (!TryGetBounds(room, out Bounds bounds))
            return Vector3.zero;

        Vector3 p = marker.position;

        float best = Mathf.Abs(bounds.max[axisA] - p[axisA]);
        Vector3 dir = dirA;

        float d = Mathf.Abs(p[axisA] - bounds.min[axisA]);
        if (d < best) { best = d; dir = -dirA; }

        d = Mathf.Abs(bounds.max[axisB] - p[axisB]);
        if (d < best) { best = d; dir = dirB; }

        d = Mathf.Abs(p[axisB] - bounds.min[axisB]);
        if (d < best) { best = d; dir = -dirB; }

        return dir;
    }
}