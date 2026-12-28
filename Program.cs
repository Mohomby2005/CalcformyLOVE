using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CalcformyLOVE
{
    internal class Program
    {
        private static readonly List<string> History = new List<string>();
        private static readonly Dictionary<string, double> Variables = new Dictionary<string, double>(
            StringComparer.OrdinalIgnoreCase);

        private static int Main(string[] args)
        {
            Console.Title = "CalcformyLOVE - Scientific Calculator";
            SafeClear();
            DrawHeader();
            Variables["pi"] = Math.PI;
            Variables["e"] = Math.E;
            Variables["ans"] = 0;

            LoadHistory();
            DrawHelp();

            while (true)
            {
                Console.WriteLine();
                WriteLabel("calc> ");
                string input = Console.ReadLine();
                if (input == null)
                {
                    break;
                }

                input = input.Trim();
                if (input.Length == 0)
                {
                    continue;
                }

                if (HandleCommand(input))
                {
                    if (input.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals("quit", StringComparison.OrdinalIgnoreCase) ||
                        input.Equals("0", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                    continue;
                }

                try
                {
                    double result = EvaluateExpression(input);
                    Variables["ans"] = result;
                    string resultText = FormatResult(result);
                    DrawStatus("= " + resultText, ConsoleColor.Green);
                    History.Add(input + " = " + resultText);
                    SaveHistory();
                }
                catch (CalculationException ex)
                {
                    DrawStatus(ex.Message, ConsoleColor.Red);
                }
                catch (OverflowException)
                {
                    DrawStatus("The result is too large.", ConsoleColor.Red);
                }
            }

            return 0;
        }

        private static bool HandleCommand(string input)
        {
            if (input.Equals("exit", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("quit", StringComparison.OrdinalIgnoreCase) ||
                input == "0")
            {
                DrawStatus("Goodbye!", ConsoleColor.Cyan);
                return true;
            }

            if (input.Equals("help", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("menu", StringComparison.OrdinalIgnoreCase) ||
                input == "?")
            {
                DrawHelp();
                return true;
            }

            if (input.Equals("clear", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("cls", StringComparison.OrdinalIgnoreCase))
            {
                SafeClear();
                DrawHeader();
                return true;
            }

            if (input.Equals("history", StringComparison.OrdinalIgnoreCase))
            {
                DrawHistory();
                return true;
            }

            if (input.Equals("vars", StringComparison.OrdinalIgnoreCase))
            {
                DrawVariables();
                return true;
            }

            if (input.Equals("save", StringComparison.OrdinalIgnoreCase))
            {
                SaveHistory();
                DrawStatus("History saved to " + GetHistoryPath(), ConsoleColor.Cyan);
                return true;
            }

            if (input.StartsWith("factors ", StringComparison.OrdinalIgnoreCase))
            {
                string numberText = input.Substring(8).Trim();
                double number;
                if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                {
                    DrawStatus("Enter a whole number after factors.", ConsoleColor.Red);
                    return true;
                }
                try
                {
                    DrawStatus("Factors: " + GetPrimeFactors(number), ConsoleColor.Green);
                }
                catch (CalculationException ex)
                {
                    DrawStatus(ex.Message, ConsoleColor.Red);
                }
                return true;
            }

            if (input.Equals("deg", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("degrees", StringComparison.OrdinalIgnoreCase))
            {
                AngleMode.Mode = AngleModeType.Degrees;
                DrawStatus("Angle mode: Degrees", ConsoleColor.Cyan);
                return true;
            }

            if (input.Equals("rad", StringComparison.OrdinalIgnoreCase) ||
                input.Equals("radians", StringComparison.OrdinalIgnoreCase))
            {
                AngleMode.Mode = AngleModeType.Radians;
                DrawStatus("Angle mode: Radians", ConsoleColor.Cyan);
                return true;
            }

            return false;
        }

        private static void SafeClear()
        {
            try
            {
                Console.Clear();
            }
            catch (IOException)
            {
            }
            catch (System.Security.SecurityException)
            {
            }
        }

        private static double EvaluateExpression(string expression)
        {
            string trimmed = expression.Trim();
            int equalsIndex = trimmed.IndexOf('=');
            if (equalsIndex > 0)
            {
                string name = trimmed.Substring(0, equalsIndex).Trim();
                if (!IsValidIdentifier(name))
                {
                    throw new CalculationException("Invalid variable name.");
                }

                if (name.Equals("pi", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("e", StringComparison.OrdinalIgnoreCase))
                {
                    throw new CalculationException("Built-in constants cannot be changed.");
                }

                double value = new ExpressionParser(trimmed.Substring(equalsIndex + 1), Variables).Parse();
                Variables[name] = value;
                return value;
            }

            return new ExpressionParser(trimmed, Variables).Parse();
        }

        private static bool IsValidIdentifier(string name)
        {
            if (string.IsNullOrEmpty(name) ||
                !(char.IsLetter(name[0]) || name[0] == '_'))
            {
                return false;
            }

            foreach (char c in name)
            {
                if (!(char.IsLetterOrDigit(c) || c == '_'))
                {
                    return false;
                }
            }

            return true;
        }

        private static string FormatResult(double value)
        {
            if (double.IsNaN(value))
            {
                return "NaN";
            }
            if (double.IsInfinity(value))
            {
                return "Infinity";
            }
            if (Math.Abs(value) >= 1000000000000d || (value != 0 && Math.Abs(value) < 0.000001d))
            {
                return value.ToString("E10", CultureInfo.InvariantCulture);
            }
            return value.ToString("0.###############", CultureInfo.InvariantCulture);
        }

        private static void LoadHistory()
        {
            try
            {
                if (File.Exists(GetHistoryPath()))
                {
                    foreach (string line in File.ReadAllLines(GetHistoryPath()))
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            History.Add(line);
                        }
                        if (History.Count >= 100)
                        {
                            break;
                        }
                    }
                }
            }
            catch (IOException)
            {
            }
        }

        private static string GetPrimeFactors(double value)
        {
            if (value < 2 || value != Math.Floor(value) || value > int.MaxValue)
            {
                throw new CalculationException("Factors requires an integer greater than 1.");
            }

            int number = (int)value;
            StringBuilder factors = new StringBuilder();
            for (int divisor = 2; divisor <= number / divisor; divisor++)
            {
                while (number % divisor == 0)
                {
                    if (factors.Length > 0)
                    {
                        factors.Append(" * ");
                    }
                    factors.Append(divisor);
                    number /= divisor;
                }
            }
            if (number > 1)
            {
                if (factors.Length > 0)
                {
                    factors.Append(" * ");
                }
                factors.Append(number);
            }
            return factors.ToString();
        }

        private static void SaveHistory()
        {
            try
            {
                File.WriteAllLines(GetHistoryPath(), History.Take(100).ToArray());
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static string GetHistoryPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CalcformyLOVE_history.txt");
        }

        private static void DrawHeader()
        {
            DrawBoxTop("CALCFORMYLOVE");
            DrawBoxLine("Scientific Console Calculator");
            DrawBoxLine("Angles: " + (AngleMode.Mode == AngleModeType.Degrees ? "Degrees" : "Radians"));
            DrawBoxBottom();
        }

        private static void DrawHelp()
        {
            Console.WriteLine();
            DrawBoxTop("OPERATIONS");
            DrawBoxLine("Arithmetic : +  -  *  /  %  ^  !");
            DrawBoxLine("Grouping   : ( expression )");
            DrawBoxLine("Variables  : x = 10  |  ans  |  pi  |  e");
            DrawBoxBottom();

            DrawBoxTop("FUNCTIONS");
            DrawBoxLine("sin cos tan asin acos atan");
            DrawBoxLine("sinh cosh tanh ln log log10 exp");
            DrawBoxLine("sqrt cbrt abs floor ceil round sign");
            DrawBoxLine("factorial gcd lcm comb perm fib prime");
            DrawBoxLine("percent deg rad");
            DrawBoxBottom();

            DrawBoxTop("COMMANDS");
            DrawBoxLine("help  history  vars  deg  rad  save  clear");
            DrawBoxLine("factors 60  |  exit");
            DrawBoxBottom();
        }

        private static void DrawHistory()
        {
            DrawBoxTop("HISTORY");
            if (History.Count == 0)
            {
                DrawBoxLine("No calculations yet.");
            }
            else
            {
                foreach (string item in History.Reverse<string>().Take(20))
                {
                    DrawBoxLine(item);
                }
            }
            DrawBoxBottom();
        }

        private static void DrawVariables()
        {
            DrawBoxTop("VARIABLES");
            foreach (KeyValuePair<string, double> variable in Variables
                .Where(v => v.Key != "pi" && v.Key != "e")
                .OrderBy(v => v.Key))
            {
                DrawBoxLine(variable.Key + " = " + FormatResult(variable.Value));
            }
            DrawBoxBottom();
        }

        private static void DrawBoxTop(string title)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+---------------- " + title + " ----------------+");
            Console.ResetColor();
        }

        private static void DrawBoxBottom()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("+------------------------------------------------+");
            Console.ResetColor();
        }

        private static void DrawBoxLine(string text)
        {
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.Write("| ");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write(text);
            Console.ResetColor();
            Console.WriteLine();
        }

        private static void DrawStatus(string message, ConsoleColor color)
        {
            Console.WriteLine();
            Console.ForegroundColor = color;
            Console.WriteLine("+------------------------------------------------+");
            Console.WriteLine("| " + message);
            Console.WriteLine("+------------------------------------------------+");
            Console.ResetColor();
        }

        private static void WriteLabel(string label)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write(label);
            Console.ResetColor();
        }
    }

    internal enum AngleModeType
    {
        Radians,
        Degrees
    }

    internal static class AngleMode
    {
        internal static AngleModeType Mode = AngleModeType.Radians;
    }

    internal sealed class CalculationException : Exception
    {
        internal CalculationException(string message)
            : base(message)
        {
        }
    }

    internal sealed class ExpressionParser
    {
        private readonly string text;
        private readonly Dictionary<string, double> variables;
        private int position;

        internal ExpressionParser(string text, Dictionary<string, double> variables)
        {
            this.text = text ?? string.Empty;
            this.variables = variables;
        }

        internal double Parse()
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new CalculationException("Enter an expression.");
            }

            double value = ParseAdditive();
            SkipWhitespace();
            if (position != text.Length)
            {
                throw new CalculationException("Unexpected character at position " + (position + 1) + ".");
            }
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new CalculationException("The expression has no finite real result.");
            }
            return value;
        }

        private double ParseAdditive()
        {
            double value = ParseMultiplicative();
            while (true)
            {
                SkipWhitespace();
                if (Match('+'))
                {
                    value += ParseMultiplicative();
                }
                else if (Match('-'))
                {
                    value -= ParseMultiplicative();
                }
                else
                {
                    return value;
                }
                CheckFinite(value);
            }
        }

        private double ParseMultiplicative()
        {
            double value = ParseUnary();
            while (true)
            {
                SkipWhitespace();
                if (Match('*'))
                {
                    value *= ParseUnary();
                }
                else if (Match('/'))
                {
                    double divisor = ParseUnary();
                    if (divisor == 0)
                    {
                        throw new CalculationException("Cannot divide by zero.");
                    }
                    value /= divisor;
                }
                else if (Match('%'))
                {
                    double divisor = ParseUnary();
                    if (divisor == 0)
                    {
                        throw new CalculationException("Cannot calculate modulo with zero.");
                    }
                    value %= divisor;
                }
                else
                {
                    return value;
                }
                CheckFinite(value);
            }
        }

        private double ParseUnary()
        {
            SkipWhitespace();
            if (Match('+'))
            {
                return ParseUnary();
            }
            if (Match('-'))
            {
                return -ParseUnary();
            }
            return ParsePower();
        }

        private double ParsePower()
        {
            double left = ParsePostfix();
            SkipWhitespace();
            if (Match('^'))
            {
                double exponent = ParseUnary();
                double result = Math.Pow(left, exponent);
                if (double.IsNaN(result))
                {
                    throw new CalculationException("The operation has no real result.");
                }
                CheckFinite(result);
                return result;
            }
            return left;
        }

        private double ParsePostfix()
        {
            double value = ParsePrimary();
            while (true)
            {
                SkipWhitespace();
                if (Match('!'))
                {
                    value = Factorial(value);
                }
                else
                {
                    return value;
                }
            }
        }

        private double ParsePrimary()
        {
            SkipWhitespace();
            if (Match('('))
            {
                double value = ParseAdditive();
                SkipWhitespace();
                if (!Match(')'))
                {
                    throw new CalculationException("Missing closing parenthesis.");
                }
                return value;
            }

            if (position < text.Length && char.IsDigit(text[position]))
            {
                return ParseNumber();
            }

            if (position < text.Length &&
                (char.IsLetter(text[position]) || text[position] == '_'))
            {
                return ParseIdentifier();
            }

            throw new CalculationException("Expected a number, variable, or function.");
        }

        private double ParseNumber()
        {
            int start = position;
            while (position < text.Length &&
                (char.IsDigit(text[position]) || text[position] == '.'))
            {
                position++;
            }
            if (position < text.Length &&
                (text[position] == 'e' || text[position] == 'E'))
            {
                position++;
                if (position < text.Length &&
                    (text[position] == '+' || text[position] == '-'))
                {
                    position++;
                }
                int exponentStart = position;
                while (position < text.Length && char.IsDigit(text[position]))
                {
                    position++;
                }
                if (position == exponentStart)
                {
                    position = start;
                }
            }

            string numberText = text.Substring(start, position - start);
            double number;
            if (!double.TryParse(numberText, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
            {
                throw new CalculationException("Invalid number.");
            }
            return number;
        }

        private double ParseIdentifier()
        {
            int start = position;
            while (position < text.Length &&
                (char.IsLetterOrDigit(text[position]) || text[position] == '_'))
            {
                position++;
            }

            string name = text.Substring(start, position - start);
            SkipWhitespace();
            if (position < text.Length && text[position] == '(')
            {
                position++;
                List<double> arguments = new List<double>();
                SkipWhitespace();
                if (position < text.Length && text[position] == ')')
                {
                    position++;
                    return EvaluateFunction(name, arguments);
                }

                while (true)
                {
                    arguments.Add(ParseAdditive());
                    SkipWhitespace();
                    if (Match(','))
                    {
                        continue;
                    }
                    if (!Match(')'))
                    {
                        throw new CalculationException("Missing closing parenthesis.");
                    }
                    break;
                }
                return EvaluateFunction(name, arguments);
            }

            double value;
            if (variables.TryGetValue(name, out value))
            {
                return value;
            }
            throw new CalculationException("Unknown variable or function: " + name);
        }

        private double EvaluateFunction(string name, List<double> args)
        {
            string lowerName = name.ToLowerInvariant();

            if (lowerName == "pi")
            {
                RequireCount(lowerName, args, 0);
                return Math.PI;
            }
            if (lowerName == "e")
            {
                RequireCount(lowerName, args, 0);
                return Math.E;
            }

            if (lowerName == "sin")
            {
                RequireCount(lowerName, args, 1);
                return Math.Sin(ToRadians(args[0]));
            }
            if (lowerName == "cos")
            {
                RequireCount(lowerName, args, 1);
                return Math.Cos(ToRadians(args[0]));
            }
            if (lowerName == "tan")
            {
                RequireCount(lowerName, args, 1);
                double angle = ToRadians(args[0]);
                if (Math.Abs(Math.Cos(angle)) < 1e-12)
                {
                    throw new CalculationException("Tangent is undefined at this angle.");
                }
                return Math.Tan(angle);
            }
            if (lowerName == "asin")
            {
                RequireCount(lowerName, args, 1);
                RequireRange(args[0], -1, 1, "asin");
                return FromRadians(Math.Asin(args[0]));
            }
            if (lowerName == "acos")
            {
                RequireCount(lowerName, args, 1);
                RequireRange(args[0], -1, 1, "acos");
                return FromRadians(Math.Acos(args[0]));
            }
            if (lowerName == "atan")
            {
                RequireCount(lowerName, args, 1);
                return FromRadians(Math.Atan(args[0]));
            }
            if (lowerName == "sinh")
            {
                RequireCount(lowerName, args, 1);
                return Math.Sinh(args[0]);
            }
            if (lowerName == "cosh")
            {
                RequireCount(lowerName, args, 1);
                return Math.Cosh(args[0]);
            }
            if (lowerName == "tanh")
            {
                RequireCount(lowerName, args, 1);
                return Math.Tanh(args[0]);
            }
            if (lowerName == "ln")
            {
                RequireCount(lowerName, args, 1);
                RequirePositive(args[0], "ln");
                return Math.Log(args[0]);
            }
            if (lowerName == "log")
            {
                if (args.Count == 1)
                {
                    RequirePositive(args[0], "log");
                    return Math.Log(args[0], 10);
                }
                if (args.Count == 2)
                {
                    RequirePositive(args[0], "log");
                    if (args[1] <= 0 || args[1] == 1)
                    {
                        throw new CalculationException("Logarithm base must be positive and not 1.");
                    }
                    return Math.Log(args[0], args[1]);
                }
                throw new CalculationException("log expects 1 or 2 arguments.");
            }
            if (lowerName == "log10")
            {
                RequireCount(lowerName, args, 1);
                RequirePositive(args[0], "log10");
                return Math.Log10(args[0]);
            }
            if (lowerName == "exp")
            {
                RequireCount(lowerName, args, 1);
                return Math.Exp(args[0]);
            }
            if (lowerName == "percent")
            {
                if (args.Count == 1)
                {
                    return args[0] / 100d;
                }
                if (args.Count == 2)
                {
                    return args[0] * args[1] / 100d;
                }
                throw new CalculationException("percent expects 1 or 2 arguments.");
            }
            if (lowerName == "deg")
            {
                RequireCount(lowerName, args, 1);
                return args[0] * 180d / Math.PI;
            }
            if (lowerName == "rad")
            {
                RequireCount(lowerName, args, 1);
                return args[0] * Math.PI / 180d;
            }
            if (lowerName == "sqrt")
            {
                RequireCount(lowerName, args, 1);
                if (args[0] < 0)
                {
                    throw new CalculationException("Cannot calculate the square root of a negative number.");
                }
                return Math.Sqrt(args[0]);
            }
            if (lowerName == "cbrt")
            {
                RequireCount(lowerName, args, 1);
                if (args[0] < 0)
                {
                    return -Math.Pow(-args[0], 1d / 3d);
                }
                return Math.Pow(args[0], 1d / 3d);
            }
            if (lowerName == "abs")
            {
                RequireCount(lowerName, args, 1);
                return Math.Abs(args[0]);
            }
            if (lowerName == "floor")
            {
                RequireCount(lowerName, args, 1);
                return Math.Floor(args[0]);
            }
            if (lowerName == "ceil")
            {
                RequireCount(lowerName, args, 1);
                return Math.Ceiling(args[0]);
            }
            if (lowerName == "round")
            {
                RequireCount(lowerName, args, 1);
                return Math.Round(args[0]);
            }
            if (lowerName == "sign")
            {
                RequireCount(lowerName, args, 1);
                return Math.Sign(args[0]);
            }
            if (lowerName == "factorial")
            {
                RequireCount(lowerName, args, 1);
                return Factorial(args[0]);
            }
            if (lowerName == "gcd")
            {
                RequireCount(lowerName, args, 2);
                return Gcd(args[0], args[1]);
            }
            if (lowerName == "lcm")
            {
                RequireCount(lowerName, args, 2);
                return Lcm(args[0], args[1]);
            }
            if (lowerName == "comb")
            {
                RequireCount(lowerName, args, 2);
                return Combination(args[0], args[1]);
            }
            if (lowerName == "perm")
            {
                RequireCount(lowerName, args, 2);
                return Permutation(args[0], args[1]);
            }
            if (lowerName == "fib")
            {
                RequireCount(lowerName, args, 1);
                return Fibonacci(args[0]);
            }
            if (lowerName == "prime")
            {
                RequireCount(lowerName, args, 1);
                return IsPrime(args[0]) ? 1 : 0;
            }
            throw new CalculationException("Unknown function: " + name);
        }

        private void RequireCount(string name, List<double> args, int count)
        {
            if (args.Count != count)
            {
                throw new CalculationException(name + " expects " + count + " argument(s).");
            }
        }

        private static void RequirePositive(double value, string name)
        {
            if (value <= 0)
            {
                throw new CalculationException(name + " requires a positive value.");
            }
        }

        private static void RequireRange(double value, double minimum, double maximum, string name)
        {
            if (value < minimum || value > maximum)
            {
                throw new CalculationException(name + " requires a value from " + minimum + " to " + maximum + ".");
            }
        }

        private static double ToRadians(double angle)
        {
            return AngleMode.Mode == AngleModeType.Degrees
                ? angle * Math.PI / 180d
                : angle;
        }

        private static double FromRadians(double angle)
        {
            return AngleMode.Mode == AngleModeType.Degrees
                ? angle * 180d / Math.PI
                : angle;
        }

        private static void CheckFinite(double value)
        {
            if (double.IsInfinity(value))
            {
                throw new CalculationException("The result is too large.");
            }
            if (double.IsNaN(value))
            {
                throw new CalculationException("The operation has no real result.");
            }
        }

        private bool MatchInternal(char expected)
        {
            SkipWhitespace();
            if (position < text.Length && text[position] == expected)
            {
                position++;
                return true;
            }
            return false;
        }

        private void SkipWhitespace()
        {
            while (position < text.Length && char.IsWhiteSpace(text[position]))
            {
                position++;
            }
        }

        private bool Match(char expected)
        {
            return MatchInternal(expected);
        }

        private static double Factorial(double value)
        {
            if (value < 0 || value != Math.Floor(value))
            {
                throw new CalculationException("Factorial requires a non-negative whole number.");
            }
            if (value > 170)
            {
                throw new CalculationException("Factorial is too large to calculate.");
            }

            double result = 1;
            for (int i = 2; i <= (int)value; i++)
            {
                result *= i;
            }
            return result;
        }

        private static long ToInteger(double value, string name)
        {
            if (value < 0 || value != Math.Floor(value) || value > long.MaxValue)
            {
                throw new CalculationException(name + " requires a non-negative whole number.");
            }
            return (long)value;
        }

        private static double Gcd(double left, double right)
        {
            long a = ToInteger(Math.Abs(left), "GCD");
            long b = ToInteger(Math.Abs(right), "GCD");
            while (b != 0)
            {
                long remainder = a % b;
                a = b;
                b = remainder;
            }
            return a;
        }

        private static double Lcm(double left, double right)
        {
            long a = ToInteger(Math.Abs(left), "LCM");
            long b = ToInteger(Math.Abs(right), "LCM");
            if (a == 0 || b == 0)
            {
                return 0;
            }
            long gcd = (long)Gcd(a, b);
            if (a > long.MaxValue / b)
            {
                throw new CalculationException("LCM is too large to calculate.");
            }
            return a / gcd * b;
        }

        private static double Combination(double nValue, double kValue)
        {
            long n = ToInteger(nValue, "Combination");
            long k = ToInteger(kValue, "Combination");
            if (k > n)
            {
                throw new CalculationException("Combination k must not exceed n.");
            }
            k = Math.Min(k, n - k);
            double result = 1;
            for (long i = 1; i <= k; i++)
            {
                result *= n - k + i;
                result /= i;
            }
            if (double.IsInfinity(result))
            {
                throw new CalculationException("Combination result is too large.");
            }
            return result;
        }

        private static double Permutation(double nValue, double kValue)
        {
            long n = ToInteger(nValue, "Permutation");
            long k = ToInteger(kValue, "Permutation");
            if (k > n)
            {
                throw new CalculationException("Permutation k must not exceed n.");
            }
            double result = 1;
            for (long i = 0; i < k; i++)
            {
                result *= n - i;
            }
            if (double.IsInfinity(result))
            {
                throw new CalculationException("Permutation result is too large.");
            }
            return result;
        }

        private static double Fibonacci(double nValue)
        {
            long n = ToInteger(nValue, "Fibonacci");
            if (n > 1476)
            {
                throw new CalculationException("Fibonacci result is too large.");
            }
            if (n == 0)
            {
                return 0;
            }
            double a = 0;
            double b = 1;
            for (long i = 2; i <= n; i++)
            {
                double next = a + b;
                a = b;
                b = next;
            }
            return n == 1 ? 1 : b;
        }

        private static bool IsPrime(double value)
        {
            if (value != Math.Floor(value) || value < 2 || value > int.MaxValue)
            {
                return false;
            }
            int n = (int)value;
            if (n % 2 == 0)
            {
                return n == 2;
            }
            int limit = (int)Math.Sqrt(n);
            for (int i = 3; i <= limit; i += 2)
            {
                if (n % i == 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
