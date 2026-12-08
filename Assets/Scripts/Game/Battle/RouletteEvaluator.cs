using System.Collections.Generic;
using Game.Utility;

namespace Game.Battle
{
    public struct RouletteCell
    {
        public int Row;
        public int Column;

        public RouletteCell(int row, int column)
        {
            Row = row;
            Column = column;
        }
    }

    public class RoulettePattern
    {
        public List<RouletteCell> CellList = new List<RouletteCell>(5);
        public RouletteLineType LineType;
        public int Symbol;
    }

    public class RouletteReach
    {
        public List<RouletteCell> CellList = new List<RouletteCell>(6);
        public bool IsHit;
    }

    public static class RouletteEvaluator
    {
        public const int RowCount = 3;
        public const int ColumnCount = 5;
        public const int CoinSymbol = 0;
        public const int WildSymbol = -1;

        public const int MinimumLineLength = 3;
        private const int FillerSymbol = -100;

        public static void Evaluate(int[,] grid, List<RoulettePattern> patternList)
        {
            patternList.Clear();
            for(int row = 0; row < RowCount; ++row)
            {
                var previousEnd = -1;
                for(int column = 0; column <= ColumnCount - MinimumLineLength; ++column)
                {
                    var end = column;
                    while (end + 1 < ColumnCount && IsRowCompatible(grid, row, column, end + 1))
                    {
                        ++end;
                    }
                    var length = end - column + 1;
                    if (length < MinimumLineLength || end <= previousEnd)
                    {
                        continue;
                    }
                    var pattern = new RoulettePattern { LineType = HorizontalType(length) };
                    for(int i = column; i <= end; ++i)
                    {
                        pattern.CellList.Add(new RouletteCell(row, i));
                    }
                    Add(grid, pattern, patternList);
                    previousEnd = end;
                }
            }

            for(int column = 0; column < ColumnCount; ++column)
            {
                TryAddLine(grid, patternList, RouletteLineType.Vertical, 0, column, 1, 0);
            }

            for(int column = 0; column <= ColumnCount - MinimumLineLength; ++column)
            {
                TryAddLine(grid, patternList, RouletteLineType.Diagonal, 0, column, 1, 1);
                TryAddLine(grid, patternList, RouletteLineType.Diagonal, RowCount - 1, column, -1, 1);
            }
        }

        public static bool IsJackpot(int[,] grid)
        {
            var symbol = WildSymbol;
            for(int row = 0; row < RowCount; ++row)
            {
                for(int column = 0; column < ColumnCount; ++column)
                {
                    if (Merge(ref symbol, grid[row, column]) == false)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public static int GetJackpotSymbol(int[,] grid)
        {
            var symbol = WildSymbol;
            for(int row = 0; row < RowCount; ++row)
            {
                for(int column = 0; column < ColumnCount; ++column)
                {
                    Merge(ref symbol, grid[row, column]);
                }
            }
            return symbol;
        }

        public static RouletteReach FindReach(int[,] grid, double missRate)
        {
            var reach = new RouletteReach();
            var last = ColumnCount - 1;
            for(int row = 0; row < RowCount; ++row)
            {
                AddReachPair(grid, reach, row, row);
            }
            AddReachPair(grid, reach, 0, 1);
            AddReachPair(grid, reach, RowCount - 1, 1);
            if (reach.CellList.Count == 0)
            {
                return null;
            }

            var patternList = new List<RoulettePattern>(4);
            var five = false;
            for(int row = 0; row < RowCount; ++row)
            {
                five |= IsRowCompatible(grid, row, 0, last - 1);
            }
            if (five == false)
            {
                var masked = (int[,])grid.Clone();
                for(int row = 0; row < RowCount; ++row)
                {
                    masked[row, last] = FillerSymbol - row;
                }
                Evaluate(masked, patternList);
                if (patternList.Count > 0)
                {
                    return null;
                }
            }

            Evaluate(grid, patternList);
            for(int i = 0; i < patternList.Count; ++i)
            {
                var cellList = patternList[i].CellList;
                reach.IsHit |= cellList[cellList.Count - 1].Column == last;
            }
            if (reach.IsHit == false && RandomUtil.Chance(missRate) == false)
            {
                return null;
            }
            return reach;
        }

        private static void AddReachPair(int[,] grid, RouletteReach reach, int thirdRow, int fourthRow)
        {
            var symbol = WildSymbol;
            if (Merge(ref symbol, grid[thirdRow, 2]) == false || Merge(ref symbol, grid[fourthRow, 3]) == false)
            {
                return;
            }
            reach.CellList.Add(new RouletteCell(thirdRow, 2));
            reach.CellList.Add(new RouletteCell(fourthRow, 3));
        }

        private static void TryAddLine(int[,] grid, List<RoulettePattern> patternList, RouletteLineType lineType,
            int row, int column, int rowStep, int columnStep)
        {
            var symbol = WildSymbol;
            var pattern = new RoulettePattern { LineType = lineType };
            for(int i = 0; i < MinimumLineLength; ++i)
            {
                var cell = new RouletteCell(row + rowStep * i, column + columnStep * i);
                if (Merge(ref symbol, grid[cell.Row, cell.Column]) == false)
                {
                    return;
                }
                pattern.CellList.Add(cell);
            }
            Add(grid, pattern, patternList);
        }

        private static void Add(int[,] grid, RoulettePattern pattern, List<RoulettePattern> patternList)
        {
            pattern.Symbol = CoinSymbol;
            for(int i = 0; i < pattern.CellList.Count; ++i)
            {
                var symbol = grid[pattern.CellList[i].Row, pattern.CellList[i].Column];
                if (symbol != WildSymbol)
                {
                    pattern.Symbol = symbol;
                    break;
                }
            }
            patternList.Add(pattern);
        }

        private static bool IsRowCompatible(int[,] grid, int row, int start, int end)
        {
            var symbol = WildSymbol;
            for(int column = start; column <= end; ++column)
            {
                if (Merge(ref symbol, grid[row, column]) == false)
                {
                    return false;
                }
            }
            return true;
        }

        private static bool Merge(ref int symbol, int next)
        {
            if (next == WildSymbol)
            {
                return true;
            }
            if (symbol == WildSymbol)
            {
                symbol = next;
                return true;
            }
            return symbol == next;
        }

        private static RouletteLineType HorizontalType(int length)
        {
            switch (length)
            {
                case 3: return RouletteLineType.Horizontal3;
                case 4: return RouletteLineType.Horizontal4;
                default: return RouletteLineType.Horizontal5;
            }
        }
    }
}
