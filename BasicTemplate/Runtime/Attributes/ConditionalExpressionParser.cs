#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
using UnityEngine.Assemblies;
#endif

namespace PJDev.DevelopKit.BasicTemplate.Runtime
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    internal sealed partial class ConditionalExpressionParser
    {
        private static readonly Dictionary<string, Type> EnumTypeCache = new(StringComparer.Ordinal);
        private static readonly HashSet<string> MissingEnumTypeCache = new(StringComparer.Ordinal);

        private readonly object context;
        private readonly string expression;
        private int index;

        public ConditionalExpressionParser(object context, string expression)
        {
            this.context = context;
            this.expression = expression ?? string.Empty;
        }

        public bool TryEvaluate(out object value, out string error)
        {
            value = null;
            error = null;
            try
            {
                value = ParseOr();
                SkipWhitespace();
                if (index != expression.Length)
                    throw Error($"Unexpected token '{expression[index]}'.");
                return true;
            }
            catch (ExpressionParseException exception)
            {
                error = $"Invalid conditional expression at {exception.Position}: {exception.Message}";
                return false;
            }
            catch (Exception exception)
            {
                error = $"Conditional expression failed: {exception.Message}";
                return false;
            }
        }

        private object ParseOr()
        {
            object left = ParseAnd();
            while (Match("||"))
            {
                object right = ParseAnd();
                left = ConditionalVisibilityAttributeDrawer.IsTruthy(left)
                       || ConditionalVisibilityAttributeDrawer.IsTruthy(right);
            }
            return left;
        }

        private object ParseAnd()
        {
            object left = ParseEquality();
            while (Match("&&"))
            {
                object right = ParseEquality();
                left = ConditionalVisibilityAttributeDrawer.IsTruthy(left)
                       && ConditionalVisibilityAttributeDrawer.IsTruthy(right);
            }
            return left;
        }

        private object ParseEquality()
        {
            object left = ParseRelational();
            while (true)
            {
                if (Match("=="))
                    left = ConditionalVisibilityAttributeDrawer.ValuesEqual(left, ParseRelational());
                else if (Match("!="))
                    left = !ConditionalVisibilityAttributeDrawer.ValuesEqual(left, ParseRelational());
                else
                    return left;
            }
        }

        private object ParseRelational()
        {
            object left = ParseUnary();
            while (true)
            {
                if (Match(">="))
                    left = Compare(left, ParseUnary()) >= 0;
                else if (Match("<="))
                    left = Compare(left, ParseUnary()) <= 0;
                else if (Match(">"))
                    left = Compare(left, ParseUnary()) > 0;
                else if (Match("<"))
                    left = Compare(left, ParseUnary()) < 0;
                else
                    return left;
            }
        }

        private object ParseUnary()
        {
            SkipWhitespace();
            if (Peek("!") && !Peek("!="))
            {
                index++;
                return !ConditionalVisibilityAttributeDrawer.IsTruthy(ParseUnary());
            }

            return ParsePrimary();
        }

        private object ParsePrimary()
        {
            SkipWhitespace();
            if (Match("("))
            {
                object value = ParseOr();
                Require(")");
                return value;
            }

            if (index >= expression.Length)
                throw Error("Expected a value.");

            char current = expression[index];
            if (current == '"' || current == '\'')
                return ParseString();

            if (char.IsDigit(current) || current == '-' && index + 1 < expression.Length && char.IsDigit(expression[index + 1]))
                return ParseNumber();

            string identifier = ParseIdentifier();
            if (string.Equals(identifier, "true", StringComparison.OrdinalIgnoreCase))
                return true;
            if (string.Equals(identifier, "false", StringComparison.OrdinalIgnoreCase))
                return false;
            if (string.Equals(identifier, "null", StringComparison.OrdinalIgnoreCase))
                return null;

            SkipWhitespace();
            bool isMethodCall = Match("(");
            if (isMethodCall)
                Require(")");
            return ResolveIdentifier(identifier + (isMethodCall ? "()" : string.Empty));
        }

        private object ResolveIdentifier(string identifier)
        {
            if (identifier == "this")
                return context;

            string memberPath = identifier.StartsWith("this.", StringComparison.Ordinal)
                ? identifier.Substring(5)
                : identifier;
            if (ConditionalVisibilityAttributeDrawer.TryGetConditionValue(
                    context,
                    memberPath,
                    out object value,
                    out _))
            {
                return value;
            }

            if (TryResolveEnumValue(identifier, out value))
                return value;

            throw Error($"Member or enum value '{identifier}' was not found.");
        }

        private bool TryResolveEnumValue(string identifier, out object value)
        {
            value = null;
            int valueSeparator = identifier.LastIndexOf('.');
            if (valueSeparator <= 0 || valueSeparator >= identifier.Length - 1)
                return false;

            string typeName = identifier.Substring(0, valueSeparator);
            string enumValueName = identifier.Substring(valueSeparator + 1);
            Type enumType = FindEnumType(typeName);
            if (enumType == null || !Enum.IsDefined(enumType, enumValueName))
                return false;

            value = Enum.Parse(enumType, enumValueName);
            return true;
        }

        private Type FindEnumType(string typeName)
        {
            string cacheKey = $"{context?.GetType().Assembly.FullName}|{typeName}";
            if (EnumTypeCache.TryGetValue(cacheKey, out Type cached))
                return cached;
            if (MissingEnumTypeCache.Contains(cacheKey))
                return null;

            Type found = FindEnumType(context?.GetType().Assembly, typeName);
            if (found == null)
            {
#if UNITY_6000_5_OR_NEWER
                var assemblies = CurrentAssemblies.GetLoadedAssemblies();
#else
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
#endif
                foreach (Assembly assembly in assemblies)
                {
                    found = FindEnumType(assembly, typeName);
                    if (found != null)
                        break;
                }
            }

            if (found != null)
                EnumTypeCache[cacheKey] = found;
            else
                MissingEnumTypeCache.Add(cacheKey);
            return found;
        }

        private static Type FindEnumType(Assembly assembly, string typeName)
        {
            if (assembly == null)
                return null;

            Type exact = assembly.GetType(typeName, false);
            if (exact?.IsEnum == true)
                return exact;

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                types = exception.Types;
            }

            for (int i = 0; i < types.Length; i++)
            {
                Type type = types[i];
                if (type?.IsEnum == true
                    && (type.Name == typeName || type.FullName == typeName))
                {
                    return type;
                }
            }

            return null;
        }

        private int Compare(object left, object right)
        {
            if (left == null || right == null)
                throw Error("Relational comparisons cannot use null.");

            if (IsNumeric(left) && IsNumeric(right))
            {
                decimal leftNumber = Convert.ToDecimal(left, CultureInfo.InvariantCulture);
                decimal rightNumber = Convert.ToDecimal(right, CultureInfo.InvariantCulture);
                return leftNumber.CompareTo(rightNumber);
            }

            if (left is string leftString && right is string rightString)
                return string.Compare(leftString, rightString, StringComparison.Ordinal);

            if (left is IComparable comparable)
            {
                try
                {
                    object converted = right.GetType() == left.GetType()
                        ? right
                        : Convert.ChangeType(right, left.GetType(), CultureInfo.InvariantCulture);
                    return comparable.CompareTo(converted);
                }
                catch
                {
                    throw Error($"Values of type '{left.GetType().Name}' and '{right.GetType().Name}' cannot be compared.");
                }
            }

            throw Error($"Type '{left.GetType().Name}' does not support relational comparisons.");
        }

        private string ParseIdentifier()
        {
            SkipWhitespace();
            int start = index;
            while (index < expression.Length)
            {
                char character = expression[index];
                if (!char.IsLetterOrDigit(character) && character != '_' && character != '.')
                    break;
                index++;
            }

            if (index == start)
                throw Error("Expected an identifier.");
            return expression.Substring(start, index - start);
        }

        private string ParseString()
        {
            char quote = expression[index++];
            var value = new System.Text.StringBuilder();
            while (index < expression.Length)
            {
                char character = expression[index++];
                if (character == quote)
                    return value.ToString();

                if (character == '\\' && index < expression.Length)
                {
                    char escaped = expression[index++];
                    value.Append(escaped switch
                    {
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        _ => escaped
                    });
                }
                else
                {
                    value.Append(character);
                }
            }

            throw Error("Unterminated string literal.");
        }

        private object ParseNumber()
        {
            int start = index;
            if (expression[index] == '-')
                index++;

            bool isFloatingPoint = false;
            while (index < expression.Length)
            {
                char character = expression[index];
                if (char.IsDigit(character))
                {
                    index++;
                    continue;
                }

                if (character == '.' || character == 'e' || character == 'E')
                {
                    isFloatingPoint = true;
                    index++;
                    if ((character == 'e' || character == 'E')
                        && index < expression.Length
                        && (expression[index] == '+' || expression[index] == '-'))
                    {
                        index++;
                    }
                    continue;
                }

                break;
            }

            string token = expression.Substring(start, index - start);
            if (!isFloatingPoint
                && long.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out long integer))
            {
                return integer;
            }

            if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double floatingPoint))
                return floatingPoint;
            throw Error($"Invalid number '{token}'.");
        }

        private static bool IsNumeric(object value)
        {
            return value != null && Type.GetTypeCode(value.GetType()) is
                TypeCode.Byte or TypeCode.SByte or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64
                or TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.Decimal or TypeCode.Double
                or TypeCode.Single;
        }

        private bool Match(string token)
        {
            SkipWhitespace();
            if (!Peek(token))
                return false;
            index += token.Length;
            return true;
        }

        private bool Peek(string token)
        {
            return index + token.Length <= expression.Length
                   && string.CompareOrdinal(expression, index, token, 0, token.Length) == 0;
        }

        private void Require(string token)
        {
            if (!Match(token))
                throw Error($"Expected '{token}'.");
        }

        private void SkipWhitespace()
        {
            while (index < expression.Length && char.IsWhiteSpace(expression[index]))
                index++;
        }

        private ExpressionParseException Error(string message) => new(message, index);

        private sealed class ExpressionParseException : Exception
        {
            public ExpressionParseException(string message, int position) : base(message)
            {
                Position = position;
            }

            public int Position { get; }
        }
    }
}
#endif
