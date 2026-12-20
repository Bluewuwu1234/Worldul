using System;
using System.Collections.Generic;
using System.Linq;
using Raylib_cs;

class Program
{
    private static readonly string[] WordList = LoadWordList();

    private static string[] LoadWordList()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "words.txt");
        if (File.Exists(path))
            return File.ReadAllLines(path).Where(word => word.Length == 5).Select(word => word.ToUpperInvariant()).ToArray();

        return new[]
        {
            "ABOUT","ABOVE","ABUSE","ACUTE","ADMIT","ADOPT","ADULT","AFTER","AGAIN","AGENT",
            "AGREE","AHEAD","ALARM","ALBUM","ALERT","ALIEN","ALIVE","ALLOW","ALONE","ALONG",
            "ALTER","ANGEL","ANGER","ANGLE","ANGRY","APPLE","APPLY","ARGUE","ARISE","ARRAY",
            "ARROW","ASIDE","ASSET","AUDIO","AVOID","AWAKE","AWARD","AWARE","BADLY","BAKER",
            "BEACH","BEGIN","BEING","BELOW","BENCH","BIRTH","BLACK","BLADE","BLAME","BLANK",
            "BLAST","BLEAK","BLIND","BLOCK","BLOOD","BOARD","BOATS","BRAIN","BRAND","BRAVE",
            "BREAD","BREAK","BRICK","BRIEF","BRING","BROAD","BROKE","BROWN","BUILD","BUYER",
            "CABLE","CALLS","CAMPS","CANAL","CARDS","CARGO","CARRY","CARTS","CATCH","CAUSE",
            "CHAIN","CHAIR","CHALK","CHAMP","CHANT","CHAOS","CHARM","CHART","CHASE","CHEAP",
            "CHEER","CHEST","CHIEF","CHILD","CHIPS","CHOIR","CHOKE","CHOSE","CLOUD","COAST",
            "COINS","COLON","COLOR","COUNT","COURT","COVER","CREEK","CROSS","CROWD","CROWN",
            "CYCLE","DAILY","DAIRY","DANCE","DEALT","DEATH","DEBUT","DECAY","DEFER","DELAY",
            "DEPTH","DERBY","DELTA","DIALS","DIARY","DIGIT","DOUBT","DOZEN","DRAFT","DRAMA",
            "DREAM","DRINK","DROVE","EARTH","EATEN","EDGEY","ELDER","ELECT","ELITE","EMPTY",
            "ENJOY","EQUAL","ERROR","EVENT","EXACT","EXIST","FAITH","FALSE","FAMILY","FAVOR"
        };
    }

    private const int ScreenWidth = 700;
    private const int ScreenHeight = 820;
    private static string SecretWord = "";
    private static readonly List<string> Guesses = new();
    private static readonly List<int[]> Feedbacks = new();
    private static string CurrentGuess = string.Empty;
    private static int Attempts = 6;
    private static bool GameOver = false;
    private static int previousGuessLength = 0;
    private static readonly Rectangle NewGameButtonRect = new(380, 620, 200, 50);

    static void Main()
    {
        InitGame();
        Raylib.SetConfigFlags(ConfigFlags.ResizableWindow);
        Raylib.InitWindow(ScreenWidth, ScreenHeight, "Wordle Desktop");
        Raylib.SetTargetFPS(60);

        // Start a background task to listen for terminal input (non-blocking)
        System.Threading.Tasks.Task.Run(() =>
        {
            string line;
            while ((line = Console.ReadLine()) != null)
            {
                if (line.Trim().Equals("WORD", StringComparison.OrdinalIgnoreCase))
                    Console.WriteLine($"Secret Word: {SecretWord}");
            }
        });

        while (!Raylib.WindowShouldClose())
        {
            Update();
            Draw();
        }

        Raylib.CloseWindow();
    }

    private static void InitGame()
    {
        SecretWord = WordList[Random.Shared.Next(WordList.Length)];
        Guesses.Clear();
        Feedbacks.Clear();
        CurrentGuess = string.Empty;
        Attempts = 6;
        GameOver = false;
    }

    private static void Update()
    {
        if (GameOver)
        {
            if (Raylib.IsKeyPressed(KeyboardKey.R))
                InitGame();

            if (Raylib.IsMouseButtonPressed(MouseButton.Left) && Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), GetNewGameRect()))
                InitGame();

            return;
        }

        int key = Raylib.GetCharPressed();
        while (key > 0)
        {
            char ch = (char)key;
            if (char.IsLetter(ch) && CurrentGuess.Length < 5)
                CurrentGuess += char.ToUpper(ch);

            key = Raylib.GetCharPressed();
        }

        CurrentGuess = CurrentGuess.ToUpperInvariant();

        if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && CurrentGuess.Length > 0)
            CurrentGuess = CurrentGuess[..^1];

        if (CurrentGuess.Length == 5 && previousGuessLength < 5)
            SubmitGuess();

        previousGuessLength = CurrentGuess.Length;

        if (Raylib.IsMouseButtonPressed(MouseButton.Left) && Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), GetNewGameRect()))
            InitGame();
    }

    private static void SubmitGuess()
    {
        if (CurrentGuess.Length != 5)
            return;

        string guess = CurrentGuess.ToUpperInvariant();

        if (guess == "WORD")
        {
            Console.WriteLine($"Secret Word: {SecretWord}");
        }

        if (!WordList.Contains(guess))
            return;

        if (Guesses.Contains(guess))
            return;

        var feedback = new int[5];
        for (int i = 0; i < 5; i++)
        {
            if (CurrentGuess[i] == SecretWord[i])
                feedback[i] = 2;
            else if (SecretWord.Contains(CurrentGuess[i]))
                feedback[i] = 1;
            else
                feedback[i] = 0;
        }

        Guesses.Add(guess);
        Feedbacks.Add(feedback);
        Attempts--;

        if (guess == SecretWord)
        {
            GameOver = true;
        }
        else if (Attempts == 0)
        {
            GameOver = true;
        }

        CurrentGuess = string.Empty;
    }

    private static void Draw()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(new Color(18, 18, 24, 255));
        int w = Raylib.GetScreenWidth();
        int h = Raylib.GetScreenHeight();
        Raylib.DrawRectangleGradientV(0, 0, w, h, new Color(30, 27, 27, 255), new Color(45, 36, 36, 255));

        DrawHeader();
        DrawGuesses();
        DrawNewGame();
        if (GameOver)
            DrawResult();

        Raylib.EndDrawing();
    }

    private static void DrawResult()
    {
        string resultText = "";
        Color resultColor = new Color(255, 255, 255, 255);

        if (Guesses.Count > 0 && Guesses[Guesses.Count - 1] == SecretWord)
        {
            resultText = "YOU WON!";
            resultColor = new Color(63, 185, 80, 255);
        }
        else
        {
            resultText = "GAME OVER";
            resultColor = new Color(255, 100, 100, 255);
        }

        int resultWidth = Raylib.MeasureText(resultText, 32);
        Raylib.DrawText(resultText, ScreenWidth - resultWidth - 20, ScreenHeight - 80, 32, resultColor);

        string secretText = $"Secret Word: {SecretWord}";
        int secretWidth = Raylib.MeasureText(secretText, 24);
        Raylib.DrawText(secretText, ScreenWidth - secretWidth - 20, ScreenHeight - 35, 24, new Color(255, 255, 255, 255));
    }

    private static void DrawHeader()
    {
        const string title = "WORDLE";
        int w = Raylib.GetScreenWidth();
        int titleWidth = Raylib.MeasureText(title, 48);
        int centerX = w / 2;

        Raylib.DrawText(title, centerX - titleWidth / 2, 60, 48, new Color(88, 166, 255, 255));
    }

    private static void DrawGuesses()
    {
        int baseWidth = ScreenWidth;
        int w = Raylib.GetScreenWidth();
        int h = Raylib.GetScreenHeight();
        float scaleX = w / (float)baseWidth;
        int startX = (int)(205 * scaleX);
        int startY = (int)(170 * scaleX);
        int boxSize = Math.Max(24, (int)(50 * scaleX));
        int gap = Math.Max(4, (int)(10 * scaleX));

        for (int row = 0; row < 6; row++)
        {
            int y = startY + row * (boxSize + gap);
            string guess = row < Guesses.Count ? Guesses[row] : row == Guesses.Count ? CurrentGuess : string.Empty;
            int[] feedback = row < Feedbacks.Count ? Feedbacks[row] : Array.Empty<int>();

            for (int i = 0; i < 5; i++)
            {
                int x = startX + i * (boxSize + gap);
                Color bg = new Color(48, 54, 61, 255);
                Color border = new Color(48, 54, 61, 255);
                Color text = new Color(191, 198, 209, 255);

                if (feedback.Length > 0)
                {
                    if (feedback[i] == 2)
                    {
                        bg = new Color(63, 185, 80, 255);
                        border = new Color(63, 185, 80, 255);
                        text = new Color(255, 255, 255, 255);
                    }
                    else if (feedback[i] == 1)
                    {
                        bg = new Color(210, 153, 34, 255);
                        border = new Color(210, 153, 34, 255);
                        text = new Color(0, 0, 0, 255);
                    }
                    else
                    {
                        bg = new Color(48, 54, 61, 255);
                        border = new Color(48, 54, 61, 255);
                        text = new Color(139, 148, 158, 255);
                    }
                }

                Raylib.DrawRectangleRounded(new Rectangle(x, y, boxSize, boxSize), 0.15f, 5, bg);
                Raylib.DrawRectangleRoundedLines(new Rectangle(x, y, boxSize, boxSize), 0.15f, 5, border);

                if (i < guess.Length)
                    Raylib.DrawText(guess[i].ToString(), x + Math.Max(8, boxSize/4), y + Math.Max(6, boxSize/6), Math.Max(14, (int)(34 * scaleX)), text);
            }
        }
    }

    private static void DrawNewGame()
    {
        var rect = GetNewGameRect();
        var newGameColor = Raylib.CheckCollisionPointRec(Raylib.GetMousePosition(), rect)
            ? new Color(37, 111, 235, 255)
            : new Color(31, 111, 235, 255);

        Raylib.DrawRectangleRounded(rect, 0.15f, 8, newGameColor);
        int newGameLabelWidth = Raylib.MeasureText("NEW GAME", 20);
        Raylib.DrawText("NEW GAME", (int)rect.X + (int)(rect.Width - newGameLabelWidth) / 2, (int)rect.Y + 16, 20, new Color(255, 255, 255, 255));
    }

    private static Rectangle GetNewGameRect()
    {
        int w = Raylib.GetScreenWidth();
        int h = Raylib.GetScreenHeight();
        int width = Math.Max(120, (int)(200 * (w / (float)ScreenWidth)));
        int height = Math.Max(36, (int)(50 * (h / (float)ScreenHeight)));
        return new Rectangle(w - width - 20, h - height - 20, width, height);
    }

}

