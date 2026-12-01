using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public int score = 0;
    public int lives = 5;
    public Text scoreText;
    public Text livesText;
    public Text gameOverText;
    public GameObject enemyPrefab;
    public int maxEnemies = 6;
    public float spawnInterval = 2.5f;

    private float spawnTimer;

    void Start()
    {
        UpdateUI();
        if (gameOverText) gameOverText.gameObject.SetActive(false);
    }

    void Update()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0 && GameObject.FindObjectsOfType<Enemy>().Length < maxEnemies)
        {
            spawnTimer = spawnInterval;
            SpawnEnemy();
        }
    }

    void SpawnEnemy()
    {
        if (enemyPrefab == null) return;
        Vector3 pos = new Vector3(Random.Range(-12f, 12f), 0f, Random.Range(8f, 26f));
        Instantiate(enemyPrefab, pos, Quaternion.Euler(0f, 180f, 0f));
    }

    public void AddScore(int v)
    {
        score += v;
        UpdateUI();
    }

    public void LoseLife()
    {
        lives--;
        UpdateUI();
        if (lives <= 0) GameOver();
    }

    void UpdateUI()
    {
        if (scoreText) scoreText.text = "得分: " + score;
        if (livesText) livesText.text = "生命: " + lives;
    }

    void GameOver()
    {
        if (gameOverText)
        {
            gameOverText.gameObject.SetActive(true);
            gameOverText.text = "游戏结束\n得分: " + score;
        }
        Time.timeScale = 0f;
    }
}
