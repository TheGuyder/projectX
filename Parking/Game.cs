namespace Parking
{
    class Game
    {
        
        public string[][] maps =
        {
            new string[]
            {
                "..V..P..V.V.",
                "..v..P..v.v.",
                ".....|......",
                ".3---1......",
                ".|..........",
                ".|.V....Hh..",
                ".|....!!....",
                ".|...!##..V.",
                ".....!##..v."
            },
            new string[]
            {
                "..Hh....V...",
                "..!##!..v...",
                "..!##!....==",
                "......V.3--.",
                "...Hh.v.|##!",
                "..!##!..|##!",
                "..!##!..|!!.",
                "......Hh|.V.",
                ".-------1.v."
            },
            new string[]
            {
                "........Hh..",
                "....V..!.3==",
                "....v.!#!|..",
                ".....V!#!|..",
                "..Hh.v.V.|V.",
                ".V...Hhv.|v.",
                ".v..!##!.|..",
                "....-----1..",
                "....##!..Hh."
            },
            new string[]
            {
                "..........P.",
                ".....!#!.|P.",
                "##!..!#!.|..",
                "!.V!!....|.V",
                "..v##.3--1.v",
                ".-----1Hh..V",
                "V...!#!....v",
                "v.V.!#!.....",
                "..v....Hh..."
            },
            new string[]
            {
                "..P....!##!V",
                "..P---0.!!.v",
                "....VV|!!...",
                "....vv|##!..",
                "..!##..Hh...",
                "!!V..3----..",
                "##v..|Hh....",
                "...Hh|..V.!#",
                ".----1..v.!#"
            }
        };

        // X и Y задают заднюю клетку нашей машины.
        public int x, y, direction, level, moves;

        // Направления по порядку: вверх, вправо, вниз, влево.
        public int[] dx = { 0, 1, 0, -1 };
        public int[] dy = { -1, 0, 1, 0 };

        public void Start(int number)
        {
            level = number;
            x = 1;
            y = 8;
            direction = 0;
            moves = 0;
        }

        bool Free(int col, int row)
        {
            if (col < 0 || col >= 12 || row < 0 || row >= 9)
                return false;

            char cell = maps[level][row][col];
            return ".|-0123!P=".Contains(cell.ToString());
        }

        // turn равен 0 для движения, -1 для левого поворота и 1 для правого.
        public bool Move(int turn)
        {
            int frontX = x + dx[direction];
            int frontY = y + dy[direction];

            if (turn == 0)
            {
                // Проверяем клетку перед капотом.
                if (!Free(frontX + dx[direction], frontY + dy[direction]))
                    return false;

                x = frontX;
                y = frontY;
            }
            else
            {
                // Задняя часть машины остаётся на месте.
                int next = (direction + turn + 4) % 4;
                if (!Free(x + dx[next], y + dy[next]))
                    return false;

                // При повороте капот проходит через угол.
                if (!Free(frontX + dx[next], frontY + dy[next]))
                    return false;

                direction = next;
            }

            moves++;
            return true;
        }

        // Опасная полоса срабатывает после шага или поворота.
        public bool OnAsphalt()
        {
            string[] map = maps[level];
            return map[y][x] == '!' || map[y + dy[direction]][x + dx[direction]] == '!';
        }

        // Ищем тротуар с противоположной стороны от стрелки.
        public int AsphaltAngle(int col, int row)
        {
            for (int i = 0; i < 4; i++)
            {
                int a = col - dx[i];
                int b = row - dy[i];
                if (a >= 0 && a < 12 && b >= 0 && b < 9 && maps[level][b][a] == '#')
                    return i * 90;
            }
            return 0;
        }

        public bool Parked()
        {
            string[] map = maps[level];
            char back = map[y][x];
            char front = map[y + dy[direction]][x + dx[direction]];
            return (back == 'P' || back == '=') && front == back;
        }
    }
}
