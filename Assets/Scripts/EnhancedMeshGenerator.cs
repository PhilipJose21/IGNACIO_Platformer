using UnityEngine;
using TMPro;
// Only job: read Inspector settings, build the pieces (mesh, world, player, renderer),
// and drive them from Start()/Update(). See GameplaySystems_README.md for how they fit together.
public class EnhancedMeshGenerator : MonoBehaviour
{
    [Header("Rendering")]
    public Material material;
    public int instanceCount = 100;
    public float width = 1f;
    public float height = 1f;
    public float depth = 1f;

    [Header("Player")]
    public float movementSpeed = 5f;
    public float gravity = 9.8f;

    [Header("Camera")]
    public PlayerCameraFollow cameraFollow;

    [Header("World Layout")]
    [Tooltip("Player, ground, and random boxes all share this Z so the scene stays on one plane.")]
    public float constantZPosition = 0f;
    public float minX = -50f;
    public float maxX = 50f;
    public float minY = -50f;
    public float maxY = 50f;
    public float playerSpawnMargin = 5f;
    public float playerClearZone = 6f;

    [Header("Ground")]
    public float groundY = -20f;
    public float groundWidth = 200f;
    public float groundDepth = 200f;

    private BoxWorld world;
    private PlayerController player;
    private InstancedBoxRenderer boxRenderer;

    [Header("Health")]
    public int startHealth = 3;
    public int maxHealth = 5;

    [Header("Power-Ups")]
    public Material powerUpMaterial;
    public int extraLifeCount = 5;

    private PlayerHealth health;
    private PowerUpManager powerUps;
    private InstancedBoxRenderer powerUpRenderer;

    [Header("Enemies")]
    public Material enemyMaterial;
    public int enemyCount = 8;
    public float enemyMinSpeed = 2f;
    public float enemyMaxSpeed = 4f;
    public float enemyMinPatrol = 3f;
    public float enemyMaxPatrol = 8f;

    [Header("Obstacles")]
    public Material hazardMaterial;
    public int wallCount = 6;
    public int platformCount = 6;
    public int hazardCount = 4;

    private ObstacleManager obstacles;
    private InstancedBoxRenderer hazardRenderer;

    private EnemyManager enemies;
    private InstancedBoxRenderer enemyRenderer;

    [Header("Goal")]
    public Material goalMaterial;
    public Vector3 goalScale = new Vector3(3f, 6f, 1f);
    public float goalEdgeMargin = 5f; 
    public float goalClearZone = 15f;
    
    public float timer = 120f;

    private GoalManager goal;
    private InstancedBoxRenderer goalRenderer;
    private bool gameWon;
    private bool gameLost;
    

    [Header("UI")]
    public TextMeshProUGUI livesText;
    public GameObject winScreen;
    public GameObject loseScreen;
    public TextMeshProUGUI timerText;

    void Start()
    {
        SetupCamera();
        winScreen?.SetActive(false);
        loseScreen?.SetActive(false);
        

        Mesh mesh = CubeMeshBuilder.Build(width, height, depth);
        boxRenderer = new InstancedBoxRenderer(mesh, material);

        CollisionManager.Instance.Clear();
        world = new BoxWorld(width, height, depth);

        float playerStartX = -groundWidth * 0.5f + playerSpawnMargin;
        Vector3 playerStart = new Vector3(playerStartX, 10, constantZPosition);
        world.CreatePlayer(playerStart);
        world.CreateGround(new Vector3(0, groundY, constantZPosition), groundWidth, groundDepth);
        world.SpawnRandomBoxes(instanceCount - 2, new Vector2(minX, maxX), new Vector2(groundY + 10f, maxY), constantZPosition);

        player = new PlayerController(world, cameraFollow, playerStart, movementSpeed, gravity);

        health = new PlayerHealth(startHealth, maxHealth);
        powerUps = new PowerUpManager(new Vector3(width, height, depth), health);
        powerUps.SpawnExtraLivesOnGround(extraLifeCount, minX, maxX, groundY + 0.5f, constantZPosition);
        powerUpRenderer = new InstancedBoxRenderer(mesh, powerUpMaterial != null ? powerUpMaterial : material);

        float groundTop = groundY + 0.5f;
        Vector3 boxSize = new Vector3(width, height, depth);

        goal = new GoalManager(boxSize);
        goal.Spawn(groundWidth * 0.5f, groundTop, constantZPosition, goalScale, goalEdgeMargin);
        goalRenderer = new InstancedBoxRenderer(mesh, goalMaterial != null ? goalMaterial : material);
        float clearHalfWidth = goal.HalfWidth + goalClearZone;

        obstacles = new ObstacleManager(world, boxSize, health);
        obstacles.ReserveArea(playerStartX, playerClearZone);
        obstacles.ReserveArea(goal.CenterX, clearHalfWidth);
        obstacles.SpawnWalls(wallCount, minX, maxX, groundTop, constantZPosition);
        obstacles.SpawnHazards(hazardCount, minX, maxX, groundTop, constantZPosition);
        obstacles.SpawnPlatforms(platformCount, minX, maxX, groundTop, constantZPosition);
        hazardRenderer = new InstancedBoxRenderer(mesh, hazardMaterial != null ? hazardMaterial : material);

        enemies = new EnemyManager(boxSize, health);
        enemies.AddKeepOut(goal.CenterX, clearHalfWidth);
        enemies.AddKeepOut(playerStartX, playerClearZone);
        enemies.SpawnOnGround(enemyCount, minX, maxX, groundTop, constantZPosition,
                            enemyMinSpeed, enemyMaxSpeed, enemyMinPatrol, enemyMaxPatrol, 0f);
        enemyRenderer = new InstancedBoxRenderer(mesh, enemyMaterial != null ? enemyMaterial : material);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        Vector3 boxSize = new Vector3(width, height, depth);
        UIElements();
        if (!gameWon)
        {
            if (!gameLost)
            {
                health.Tick(dt);
                player.Tick(dt);
                powerUps.Tick(player.Position, boxSize);
                enemies.Tick(dt, player, boxSize);
                obstacles.Tick(player.Position, boxSize);
            }

            goal.Tick(player.Position, boxSize);
            if (goal.Reached) gameWon = true;
            if (health.Health <= 0) gameLost = true;
        }

        boxRenderer.Render(world.Matrices);
        powerUpRenderer.Render(powerUps.Matrices);
        enemyRenderer.Render(enemies.Matrices);
        hazardRenderer.Render(obstacles.HazardMatrices);
        goalRenderer.Render(goal.Matrices);
    }

    private void SetupCamera()
    {
        if (cameraFollow != null) return;

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            cameraFollow = mainCamera.GetComponent<PlayerCameraFollow>();
            if (cameraFollow == null)
            {
                cameraFollow = mainCamera.gameObject.AddComponent<PlayerCameraFollow>();
            }
        }
        else
        {
            GameObject cameraObj = new GameObject("PlayerCamera");
            Camera cam = cameraObj.AddComponent<Camera>();
            cameraFollow = cameraObj.AddComponent<PlayerCameraFollow>();
            cam.tag = "MainCamera";
        }

        cameraFollow.offset = new Vector3(0, 0, -15);
        cameraFollow.smoothSpeed = 0.1f;
    }

    public void AddRandomBox()
    {
        world.AddRandomBox(new Vector2(minX, maxX), new Vector2(minY, maxY), constantZPosition);
    }

    private void UIElements()
    {
        if (livesText != null) livesText.text = "Lives: " + health.Health;
        if (gameWon)
        {
            if (winScreen != null) winScreen.SetActive(true);
        }
        else if (gameLost)
        {
            if (loseScreen != null) loseScreen.SetActive(true);
        }

        if (timer <= 0f && !gameWon && !gameLost)
        {
            gameLost = true;
        }
        else
        {
            timer -= Time.deltaTime;
            if (timerText != null) timerText.text = "Time: " + Mathf.CeilToInt(timer).ToString();
        }
    } 
}
