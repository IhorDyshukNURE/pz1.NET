using System;
using System.Diagnostics;
using System.Globalization;
using System.Threading;

namespace pz1;

public static class Program
{
    private const double SumTolerance = 1e-9;

    public static void Main(string[] args)
    {
        var data = ReadVectorElements();
        var threadCount = ReadPositiveInt("Введіть кількість потоків: ");

        var singleSummator = new SingleThreadVectorSummator();
        var multiSummator = new MultiThreadVectorSummator();

        var singleThreadResult = Measure(() => singleSummator.Sum(data));
        var multiThreadResult = Measure(() => multiSummator.Sum(data, threadCount));

        Console.WriteLine();
        Console.WriteLine($"Однопотокова сума: {singleThreadResult.Sum:F6}, час: {singleThreadResult.Duration.TotalMilliseconds:F3} мс");
        Console.WriteLine($"Багатопотокова сума: {multiThreadResult.Sum:F6}, час: {multiThreadResult.Duration.TotalMilliseconds:F3} мс");

        var speedup = multiThreadResult.Duration == TimeSpan.Zero
            ? double.PositiveInfinity
            : singleThreadResult.Duration.TotalMilliseconds / multiThreadResult.Duration.TotalMilliseconds;

        Console.WriteLine($"Прискорення: {speedup:F2} рази");

        if (Math.Abs(singleThreadResult.Sum - multiThreadResult.Sum) > SumTolerance)
        {
            Console.WriteLine("Увага: результати не співпадають, перевірте реалізацію!");
        }

        Console.WriteLine();
        Console.WriteLine("Роботу завершено. Натисніть Enter для виходу.");
        Console.ReadLine();
    }

    private static int ReadPositiveInt(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();

            if (!int.TryParse(input, out var value) || value <= 0)
            {
                Console.WriteLine("Потрібно вказати додатне ціле число. Спробуйте ще раз.");
                continue;
            }

            return value;
        }
    }

    private static SummationResult Measure(Func<double> action)
    {
        var stopwatch = Stopwatch.StartNew();
        var sum = action();
        stopwatch.Stop();

        return new SummationResult(sum, stopwatch.Elapsed);
    }

    private static double[] ReadVectorElements()
    {
        while (true)
        {
            Console.Write("Введіть елементи вектора розділяючи їх пробілами:");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                Console.WriteLine("Рядок не може бути порожнім. Спробуйте знову.");
                continue;
            }

            var tokens = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            var result = new double[tokens.Length];
            var parseSucceeded = true;

            for (var i = 0; i < tokens.Length; i++)
            {
                var cleanedToken = tokens[i].Replace(',', '.');
                if (!double.TryParse(
                        cleanedToken,
                        NumberStyles.Float | NumberStyles.AllowThousands,
                        CultureInfo.InvariantCulture,
                        out var value))
                {
                    Console.WriteLine($"Не вдалося розпізнати значення \"{tokens[i]}\". Спробуйте знову.");
                    parseSucceeded = false;
                    break;
                }

                result[i] = value;
            }

            if (parseSucceeded)
            {
                if (result.Length == 0)
                {
                    Console.WriteLine("Необхідно вказати хоча б один елемент. Спробуйте знову.");
                    continue;
                }

                return result;
            }
        }
    }
}

public sealed class SingleThreadVectorSummator
{
    public double Sum(double[] vector)
    {
        var total = 0.0;

        for (var i = 0; i < vector.Length; i++)
        {
            total += vector[i];
        }

        return total;
    }
}

public sealed class MultiThreadVectorSummator
{
    public double Sum(double[] vector, int threadCount)
    {
        if (threadCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(threadCount), "Кількість потоків має бути більшою за нуль.");
        }

        if (threadCount > vector.Length)
        {
            threadCount = vector.Length;
        }

        var threads = new Thread[threadCount];
        var partialSums = new double[threadCount];
        var chunkSize = (int)Math.Ceiling((double)vector.Length / threadCount);

        for (var i = 0; i < threadCount; i++)
        {
            var index = i;
            threads[index] = new Thread(() =>
            {
                var start = index * chunkSize;
                var end = Math.Min(start + chunkSize, vector.Length);

                var localSum = 0.0;
                for (var j = start; j < end; j++)
                {
                    localSum += vector[j];
                }

                partialSums[index] = localSum;
            })
            {
                IsBackground = true,
                Name = $"SummatorThread-{index}"
            };

            threads[index].Start();
        }

        for (var i = 0; i < threadCount; i++)
        {
            threads[i].Join();
        }

        var total = 0.0;
        for (var i = 0; i < partialSums.Length; i++)
        {
            total += partialSums[i];
        }

        return total;
    }
}

public sealed record SummationResult(double Sum, TimeSpan Duration);
