using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Diagnostics;

namespace Lab1.Wpf
{
    public static class MatrixMultiplier
    {
        /// <summary>
        /// Генерирует случайную целочисленную матрицу size×size,
        /// где каждый элемент — в диапазоне [minValue, maxValue).
        /// </summary>
        public static int[,] RandomMatrix(int size, int minValue, int maxValue, Random rng)
        {
            var M = new int[size, size];
            for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                    M[i, j] = rng.Next(minValue, maxValue);
            return M;
        }
        /// <summary>
        /// Генерирует целочисленную матрицу rows×cols.
        /// </summary>
        public static int[,] RandomMatrix(int rows, int cols, int minValue, int maxValue, Random rng)
        {
            var M = new int[rows, cols];
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                    M[i, j] = rng.Next(minValue, maxValue);
            return M;
        }

        /// <summary>
        /// Умножение прямоугольных матриц: A (rows × inner) * B (inner × cols) = C (rows × cols)
        /// Ожидается, что A.GetLength(1) == B.GetLength(0)
        /// </summary>
        public static int[,] Multiply(int[,] A, int[,] B)
        {
            int rows = A.GetLength(0);
            int inner = A.GetLength(1);
            int cols = B.GetLength(1);
            var C = new int[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                for (int k = 0; k < inner; k++)
                {
                    int aik = A[i, k];
                    if (aik == 0) continue; // небольшая оптимизация для разрежённых матриц
                    for (int j = 0; j < cols; j++)
                    {
                        C[i, j] += aik * B[k, j];
                    }
                }
            }
            return C;
        }

    }
}
