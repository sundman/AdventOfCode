using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ConsoleApp
{
    internal class Day10  : IDay
    {
        private record Machine(int[] LightsTarget, int[][] ButtonIndices, int[] JoltTargets);

        private List<Machine> _machines = new();

        public void ReadInput()
        {
            var filename = Debugger.IsAttached ? "Example.txt" : "Input.txt";
            var path = Path.Combine(AppContext.BaseDirectory, "Days", "10", filename);
            var lines = File.ReadAllLines(path);

            var lineRx = new Regex(@"^\s*\[(?<lights>[#\.]+)\]\s*(?<buttons>(\([^\)]*\)\s*)+)\{(?<jolts>[^\}]*)\}\s*$");
            var buttonRx = new Regex(@"\(([^\)]*)\)");

            foreach (var raw in lines.Where(l => !string.IsNullOrWhiteSpace(l)))
            {
                var m = lineRx.Match(raw);
                if (!m.Success)
                    throw new InvalidDataException($"Unexpected line format: {raw}");

                var lightsStr = m.Groups["lights"].Value;
                var lightsTarget = lightsStr.Select(ch => ch == '#' ? 1 : 0).ToArray();

                var buttonMatches = buttonRx.Matches(m.Groups["buttons"].Value);
                var buttons = new List<int[]>();
                foreach (Match bm in buttonMatches)
                {
                    var content = bm.Groups[1].Value.Trim();
                    buttons.Add(string.IsNullOrEmpty(content)
                        ? Array.Empty<int>()
                        : content.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(s => int.Parse(s.Trim(), CultureInfo.InvariantCulture))
                                 .ToArray());
                }

                var joltTargets = m.Groups["jolts"].Value.Trim()
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => int.Parse(s.Trim(), CultureInfo.InvariantCulture))
                    .ToArray();

                _machines.Add(new Machine(lightsTarget, buttons.ToArray(), joltTargets));
            }
        }

       


        public decimal Part1()
        {
            long total = 0;
            foreach (var machine in _machines)
            {
                var n = machine.LightsTarget.Length;
                var cols = machine.ButtonIndices.Length;

                var A = new int[n][];
                for (int r = 0; r < n; r++) A[r] = new int[cols];
                for (int c = 0; c < cols; c++)
                    foreach (var idx in machine.ButtonIndices[c])
                        if (idx < n) A[idx][c] = 1;

                total += SolveMod2MinWeight(A, machine.LightsTarget);
            }
            return total;
        }

        public decimal Part2()
        {
            long total = 0;
            foreach (var machine in _machines)
            {
                var m = machine.JoltTargets.Length;
                var n = machine.ButtonIndices.Length;

                var colVecs = new int[n][];
                for (int j = 0; j < n; j++)
                {
                    colVecs[j] = new int[m];
                    foreach (var idx in machine.ButtonIndices[j])
                        if (idx >= 0 && idx < m) colVecs[j][idx] = 1;
                }

                total += SolveJoltMinPresses(colVecs, machine.JoltTargets, m, n);
            }
            return total;
        }

        private static long SolveJoltMinPresses(int[][] colVecs, int[] target, int m, int n)
        {
            var lb = new double[n];
            var ub = new double[n];
            for (int j = 0; j < n; j++)
            {
                lb[j] = 0;
                ub[j] = double.PositiveInfinity;
            }

            long bestObj = long.MaxValue;
            long[]? bestSol = null;
            BranchAndBound(colVecs, target, m, n, lb, ub, ref bestObj, ref bestSol, 0);

            if (bestSol == null)
                throw new InvalidOperationException("Could not find integer solution");

            return bestObj;
        }

        private static void BranchAndBound(
            int[][] colVecs, int[] target, int m, int n,
            double[] lb, double[] ub,
            ref long bestObj, ref long[]? bestSol,
            int depth)
        {
            var lpSol = SolveBoundedLp(colVecs, target, m, n, lb, ub);
            if (lpSol == null)
                return;

            double lpObj = 0;
            for (int j = 0; j < n; j++)
                lpObj += lpSol[j];

            if (lpObj >= bestObj - 1e-6)
                return;

            int branchVar = -1;
            double bestFracDist = 1.0;
            for (int j = 0; j < n; j++)
            {
                double frac = lpSol[j] - Math.Floor(lpSol[j]);
                if (frac > 1e-6 && frac < 1 - 1e-6)
                {
                    double dist = Math.Abs(frac - 0.5);
                    if (branchVar == -1 || dist < bestFracDist)
                    {
                        bestFracDist = dist;
                        branchVar = j;
                    }
                }
            }

            if (branchVar == -1)
            {
                var x = new long[n];
                for (int j = 0; j < n; j++) x[j] = (long)Math.Round(lpSol[j]);

                if (IsIntegerFeasible(colVecs, target, x, m, n))
                {
                    long obj = x.Sum();
                    if (obj < bestObj)
                    {
                        bestObj = obj;
                        bestSol = x;
                    }
                }
                return;
            }

            double val = lpSol[branchVar];
            double floorVal = Math.Floor(val);
            double ceilVal = floorVal + 1;

            // Branch 1: x[branchVar] <= floor(val)
            double oldUb = ub[branchVar];
            ub[branchVar] = floorVal;
            if (ub[branchVar] >= lb[branchVar])
                BranchAndBound(colVecs, target, m, n, lb, ub, ref bestObj, ref bestSol, depth + 1);
            ub[branchVar] = oldUb;

            // Branch 2: x[branchVar] >= ceil(val)
            double oldLb = lb[branchVar];
            lb[branchVar] = ceilVal;
            if (lb[branchVar] <= ub[branchVar])
                BranchAndBound(colVecs, target, m, n, lb, ub, ref bestObj, ref bestSol, depth + 1);
            lb[branchVar] = oldLb;
        }

        /// <summary>
        /// Solve LP: minimize sum(x_j) subject to A*x = target, lb &lt;= x &lt;= ub.
        /// Handles equality constraints (needing artificials) and inequality upper-bound
        /// constraints (using natural slacks) correctly in a two-phase simplex.
        /// </summary>
        private static double[]? SolveBoundedLp(int[][] colVecs, int[] target, int m, int n, double[] lb, double[] ub)
        {
            // Variable substitution: y_j = x_j - lb_j >= 0
            var adjTarget = new double[m];
            for (int i = 0; i < m; i++)
            {
                adjTarget[i] = target[i];
                for (int j = 0; j < n; j++)
                    adjTarget[i] -= colVecs[j][i] * lb[j];
            }

            // Collect finite upper-bound constraints: y_j <= ub_j - lb_j
            var ubList = new List<(int idx, double limit)>();
            for (int j = 0; j < n; j++)
            {
                if (!double.IsPositiveInfinity(ub[j]))
                {
                    double limit = ub[j] - lb[j];
                    if (limit < -1e-9) return null; // infeasible
                    ubList.Add((j, limit));
                }
            }

            int nEq = m;             // number of equality constraints
            int nIneq = ubList.Count; // number of <= inequality constraints
            int totalRows = nEq + nIneq;

            // Variables layout in tableau:
            //   [0..n-1]                     = original y variables
            //   [n..n+nIneq-1]               = slack variables for inequality constraints
            //   [n+nIneq..n+nIneq+nEq-1]     = artificial variables for equality constraints
            int nSlack = nIneq;
            int nArt = nEq;
            int totalVars = n + nSlack + nArt;

            var tab = new double[totalRows + 1][];

            // Equality rows: A_eq * y + artificial = adjTarget
            for (int i = 0; i < nEq; i++)
            {
                tab[i] = new double[totalVars + 1];
                double sign = 1.0;
                if (adjTarget[i] < 0)
                    sign = -1.0;
                for (int j = 0; j < n; j++)
                    tab[i][j] = colVecs[j][i] * sign;
                tab[i][n + nSlack + i] = 1.0; // artificial
                tab[i][totalVars] = adjTarget[i] * sign;
            }

            // Inequality rows: y_j + slack = limit
            for (int k = 0; k < nIneq; k++)
            {
                tab[nEq + k] = new double[totalVars + 1];
                tab[nEq + k][ubList[k].idx] = 1.0;
                tab[nEq + k][n + k] = 1.0; // slack
                tab[nEq + k][totalVars] = ubList[k].limit;
            }

            var basis = new int[totalRows];
            // Inequality rows start with slacks in basis
            for (int k = 0; k < nIneq; k++)
                basis[nEq + k] = n + k;
            // Equality rows start with artificials in basis
            for (int i = 0; i < nEq; i++)
                basis[i] = n + nSlack + i;

            // === Phase 1: minimize sum of artificials ===
            tab[totalRows] = new double[totalVars + 1];
            // Phase 1 objective: only sum artificial rows
            for (int i = 0; i < nEq; i++)
                for (int j = 0; j <= totalVars; j++)
                    tab[totalRows][j] -= tab[i][j];

            if (!Pivot(tab, basis, totalRows, totalVars)) return null;

            // Check phase 1 objective ~ 0
            if (tab[totalRows][totalVars] < -1e-8) return null;

            // Check no artificial is in basis with nonzero value
            for (int i = 0; i < totalRows; i++)
            {
                if (basis[i] >= n + nSlack) // artificial
                {
                    if (Math.Abs(tab[i][totalVars]) > 1e-8)
                        return null; // infeasible

                    // Degenerate — pivot out the artificial
                    bool pivoted = false;
                    for (int j = 0; j < n + nSlack; j++)
                    {
                        if (Math.Abs(tab[i][j]) > 1e-12)
                        {
                            double piv = tab[i][j];
                            for (int k = 0; k <= totalVars; k++) tab[i][k] /= piv;
                            for (int r = 0; r <= totalRows; r++)
                            {
                                if (r != i)
                                {
                                    double factor = tab[r][j];
                                    if (Math.Abs(factor) > 1e-15)
                                        for (int k = 0; k <= totalVars; k++)
                                            tab[r][k] -= factor * tab[i][k];
                                }
                            }
                            basis[i] = j;
                            pivoted = true;
                            break;
                        }
                    }
                    // If can't pivot out, row is redundant — leave it
                    if (!pivoted) { }
                }
            }

            // === Phase 2: minimize sum(y_j) with artificials locked out ===
            tab[totalRows] = new double[totalVars + 1];
            // Objective: minimize sum of y_j (original variables only)
            for (int j = 0; j < n; j++)
                tab[totalRows][j] = 1.0;

            // Adjust objective for basic variables
            for (int i = 0; i < totalRows; i++)
            {
                if (basis[i] < n)
                {
                    double coeff = tab[totalRows][basis[i]];
                    if (Math.Abs(coeff) > 1e-12)
                        for (int j = 0; j <= totalVars; j++)
                            tab[totalRows][j] -= coeff * tab[i][j];
                }
            }

            // Lock out artificials with big-M cost
            for (int j = n + nSlack; j < totalVars; j++)
            {
                bool inBasis = false;
                for (int i = 0; i < totalRows; i++)
                    if (basis[i] == j) { inBasis = true; break; }
                if (!inBasis)
                    tab[totalRows][j] = 1e20;
            }

            if (!Pivot(tab, basis, totalRows, totalVars)) return null;

            // Extract solution
            var y = new double[n];
            for (int i = 0; i < totalRows; i++)
                if (basis[i] < n)
                    y[basis[i]] = tab[i][totalVars];

            // Shift back: x_j = y_j + lb_j
            var result = new double[n];
            for (int j = 0; j < n; j++)
            {
                result[j] = y[j] + lb[j];
                // Clamp to bounds for numerical safety
                if (result[j] < lb[j] - 1e-6) return null;
                if (!double.IsPositiveInfinity(ub[j]) && result[j] > ub[j] + 1e-6) return null;
                result[j] = Math.Max(result[j], lb[j]);
                if (!double.IsPositiveInfinity(ub[j]))
                    result[j] = Math.Min(result[j], ub[j]);
            }

            return result;
        }

        private static bool IsIntegerFeasible(int[][] colVecs, int[] target, long[] x, int m, int n)
        {
            for (int j = 0; j < n; j++)
                if (x[j] < 0) return false;

            for (int i = 0; i < m; i++)
            {
                long sum = 0;
                for (int j = 0; j < n; j++)
                    sum += (long)colVecs[j][i] * x[j];
                if (sum != target[i]) return false;
            }
            return true;
        }

        private static bool Pivot(double[][] tab, int[] basis, int m, int totalVars)
        {
            const int maxIter = 100_000;
            for (int iter = 0; iter < maxIter; iter++)
            {
                int enter = -1;
                for (int j = 0; j < totalVars; j++)
                {
                    if (tab[m][j] < -1e-9) { enter = j; break; }
                }
                if (enter == -1) return true;

                int leave = -1;
                double minRatio = double.PositiveInfinity;
                for (int i = 0; i < m; i++)
                {
                    if (tab[i][enter] > 1e-12)
                    {
                        double ratio = tab[i][totalVars] / tab[i][enter];
                        if (ratio < minRatio - 1e-12)
                        {
                            minRatio = ratio;
                            leave = i;
                        }
                    }
                }
                if (leave == -1) return false;

                double piv = tab[leave][enter];
                for (int j = 0; j <= totalVars; j++) tab[leave][j] /= piv;

                for (int i = 0; i <= m; i++)
                {
                    if (i != leave)
                    {
                        double factor = tab[i][enter];
                        if (Math.Abs(factor) > 1e-15)
                            for (int j = 0; j <= totalVars; j++)
                                tab[i][j] -= factor * tab[leave][j];
                    }
                }
                basis[leave] = enter;
            }
            return true;
        }

        private static int SolveMod2MinWeight(int[][] A, int[] b)
        {
            int rows = A.Length;
            int cols = rows == 0 ? 0 : A[0].Length;

            var mat = new int[rows][];
            for (int r = 0; r < rows; r++)
            {
                mat[r] = new int[cols + 1];
                for (int c = 0; c < cols; c++) mat[r][c] = A[r][c] & 1;
                mat[r][cols] = b[r] & 1;
            }

            var pivotCol = new int[cols];
            Array.Fill(pivotCol, -1);
            int rank = 0;
            for (int c = 0; c < cols && rank < rows; c++)
            {
                int sel = -1;
                for (int r = rank; r < rows; r++)
                    if (mat[r][c] == 1) { sel = r; break; }
                if (sel == -1) continue;

                (mat[rank], mat[sel]) = (mat[sel], mat[rank]);
                pivotCol[c] = rank;

                for (int r = 0; r < rows; r++)
                    if (r != rank && mat[r][c] == 1)
                        for (int j = c; j <= cols; j++)
                            mat[r][j] ^= mat[rank][j];
                rank++;
            }

            for (int r = rank; r < rows; r++)
                if (mat[r][cols] == 1) return int.MaxValue;

            var xPart = new int[cols];
            for (int c = 0; c < cols; c++)
                if (pivotCol[c] != -1) xPart[c] = mat[pivotCol[c]][cols];

            var freeVars = new List<int>();
            for (int c = 0; c < cols; c++)
                if (pivotCol[c] == -1) freeVars.Add(c);

            var basisVecs = new List<int[]>();
            foreach (var f in freeVars)
            {
                var vec = new int[cols];
                vec[f] = 1;
                for (int c = 0; c < cols; c++)
                    if (pivotCol[c] != -1) vec[c] = mat[pivotCol[c]][f];
                basisVecs.Add(vec);
            }

            int dim = basisVecs.Count;
            int minWeight = xPart.Sum();

            if (dim <= 22)
            {
                int total = 1 << dim;
                for (int mask = 1; mask < total; mask++)
                {
                    int w = 0;
                    for (int k = 0; k < cols; k++)
                    {
                        int v = xPart[k];
                        for (int j = 0; j < dim; j++)
                            if (((mask >> j) & 1) == 1) v ^= basisVecs[j][k];
                        w += v;
                        if (w >= minWeight) break;
                    }
                    if (w < minWeight) minWeight = w;
                }
            }

            return minWeight;
        }
    }
}