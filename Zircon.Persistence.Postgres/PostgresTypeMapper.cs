using Library;
using MirDB;
using NpgsqlTypes;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Drawing;
using System.Linq;
using System.Text.Json;

namespace Zircon.Persistence.Postgres
{
    public sealed class PostgresColumnSpec
    {
        public string SqlType { get; }
        public NpgsqlDbType ParameterDbType { get; }
        public Func<object, object> ToParameterValue { get; }
        public Func<DbDataReader, int, object> FromReader { get; }

        public PostgresColumnSpec(
            string sqlType,
            NpgsqlDbType parameterDbType,
            Func<object, object> toParameterValue,
            Func<DbDataReader, int, object> fromReader)
        {
            SqlType = sqlType;
            ParameterDbType = parameterDbType;
            ToParameterValue = toParameterValue;
            FromReader = fromReader;
        }
    }

    internal static class PostgresTypeMapper
    {
        private static readonly PostgresColumnSpec PrimaryKeySpec = new PostgresColumnSpec(
            "INTEGER PRIMARY KEY",
            NpgsqlDbType.Integer,
            v => Convert.ToInt32(v ?? 0),
            (r, ord) => r.GetInt32(ord));

        private static readonly PostgresColumnSpec ForeignKeySpec = new PostgresColumnSpec(
            "INTEGER NULL",
            NpgsqlDbType.Integer,
            v =>
            {
                int id = v is int i ? i : (v is long l ? (int)l : 0);
                return id > 0 ? id : DBNull.Value;
            },
            (r, ord) => r.IsDBNull(ord) ? 0 : r.GetInt32(ord));

        private static readonly Dictionary<Type, PostgresColumnSpec> SpecsByClrType = BuildMap();

        public static PostgresColumnSpec Resolve(DBValue dbValue, bool isPrimaryKey, bool isForeignKey)
        {
            if (isPrimaryKey) return PrimaryKeySpec;
            if (isForeignKey) return ForeignKeySpec;

            if (SpecsByClrType.TryGetValue(dbValue.PropertyType, out PostgresColumnSpec spec))
                return spec;

            throw new NotSupportedException($"Unsupported MirDB property type '{dbValue.PropertyType.FullName}' on property '{dbValue.PropertyName}'.");
        }

        private static Dictionary<Type, PostgresColumnSpec> BuildMap()
        {
            return new Dictionary<Type, PostgresColumnSpec>
            {
                [typeof(bool)] = new PostgresColumnSpec(
                    "BOOLEAN NOT NULL DEFAULT FALSE",
                    NpgsqlDbType.Boolean,
                    v => v is bool b && b,
                    (r, ord) => r.GetBoolean(ord)),

                [typeof(byte)] = new PostgresColumnSpec(
                    "SMALLINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Smallint,
                    v => v == null ? (short)0 : Convert.ToInt16(v),
                    (r, ord) => checked((byte)r.GetInt16(ord))),

                [typeof(sbyte)] = new PostgresColumnSpec(
                    "SMALLINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Smallint,
                    v => v == null ? (short)0 : Convert.ToInt16(v),
                    (r, ord) => checked((sbyte)r.GetInt16(ord))),

                [typeof(short)] = new PostgresColumnSpec(
                    "SMALLINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Smallint,
                    v => v == null ? (short)0 : Convert.ToInt16(v),
                    (r, ord) => r.GetInt16(ord)),

                [typeof(ushort)] = new PostgresColumnSpec(
                    "INTEGER NOT NULL DEFAULT 0",
                    NpgsqlDbType.Integer,
                    v => v == null ? 0 : Convert.ToInt32(v),
                    (r, ord) => checked((ushort)r.GetInt32(ord))),

                [typeof(int)] = new PostgresColumnSpec(
                    "INTEGER NOT NULL DEFAULT 0",
                    NpgsqlDbType.Integer,
                    v => v == null ? 0 : Convert.ToInt32(v),
                    (r, ord) => r.GetInt32(ord)),

                [typeof(uint)] = new PostgresColumnSpec(
                    "BIGINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Bigint,
                    v => v == null ? 0L : Convert.ToInt64(v),
                    (r, ord) => checked((uint)r.GetInt64(ord))),

                [typeof(long)] = new PostgresColumnSpec(
                    "BIGINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Bigint,
                    v => v == null ? 0L : Convert.ToInt64(v),
                    (r, ord) => r.GetInt64(ord)),

                [typeof(ulong)] = new PostgresColumnSpec(
                    "NUMERIC(20,0) NOT NULL DEFAULT 0",
                    NpgsqlDbType.Numeric,
                    v => v == null ? 0m : (decimal)Convert.ToUInt64(v),
                    (r, ord) => decimal.ToUInt64(r.GetDecimal(ord))),

                [typeof(float)] = new PostgresColumnSpec(
                    "REAL NOT NULL DEFAULT 0",
                    NpgsqlDbType.Real,
                    v => v == null ? 0f : Convert.ToSingle(v),
                    (r, ord) => r.GetFloat(ord)),

                [typeof(double)] = new PostgresColumnSpec(
                    "DOUBLE PRECISION NOT NULL DEFAULT 0",
                    NpgsqlDbType.Double,
                    v => v == null ? 0d : Convert.ToDouble(v),
                    (r, ord) => r.GetDouble(ord)),

                [typeof(decimal)] = new PostgresColumnSpec(
                    "NUMERIC NOT NULL DEFAULT 0",
                    NpgsqlDbType.Numeric,
                    v => v == null ? 0m : Convert.ToDecimal(v),
                    (r, ord) => r.GetDecimal(ord)),

                [typeof(char)] = new PostgresColumnSpec(
                    "TEXT NOT NULL DEFAULT ''",
                    NpgsqlDbType.Text,
                    v => v is char c ? (c == '\0' ? string.Empty : c.ToString()) : string.Empty,
                    (r, ord) =>
                    {
                        if (r.IsDBNull(ord)) return '\0';
                        string s = r.GetString(ord);
                        return s.Length > 0 ? s[0] : '\0';
                    }),

                [typeof(string)] = new PostgresColumnSpec(
                    "TEXT NOT NULL DEFAULT ''",
                    NpgsqlDbType.Text,
                    v => (string)v ?? string.Empty,
                    (r, ord) => r.IsDBNull(ord) ? string.Empty : r.GetString(ord)),

                [typeof(Color)] = new PostgresColumnSpec(
                    "INTEGER NOT NULL DEFAULT 0",
                    NpgsqlDbType.Integer,
                    v => v is Color c ? c.ToArgb() : 0,
                    (r, ord) => Color.FromArgb(r.GetInt32(ord))),

                [typeof(DateTime)] = new PostgresColumnSpec(
                    "BIGINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Bigint,
                    v => v is DateTime dt ? dt.ToBinary() : DateTime.MinValue.ToBinary(),
                    (r, ord) => DateTime.FromBinary(r.GetInt64(ord))),

                [typeof(TimeSpan)] = new PostgresColumnSpec(
                    "BIGINT NOT NULL DEFAULT 0",
                    NpgsqlDbType.Bigint,
                    v => v is TimeSpan ts ? ts.Ticks : 0L,
                    (r, ord) => TimeSpan.FromTicks(r.GetInt64(ord))),

                [typeof(Point)] = new PostgresColumnSpec(
                    "INTEGER[] NOT NULL DEFAULT ARRAY[0,0]",
                    NpgsqlDbType.Array | NpgsqlDbType.Integer,
                    v => v is Point p ? new[] { p.X, p.Y } : new[] { 0, 0 },
                    (r, ord) =>
                    {
                        int[] coords = r.GetFieldValue<int[]>(ord);
                        return coords is { Length: >= 2 } ? new Point(coords[0], coords[1]) : Point.Empty;
                    }),

                [typeof(Size)] = new PostgresColumnSpec(
                    "INTEGER[] NOT NULL DEFAULT ARRAY[0,0]",
                    NpgsqlDbType.Array | NpgsqlDbType.Integer,
                    v => v is Size s ? new[] { s.Width, s.Height } : new[] { 0, 0 },
                    (r, ord) =>
                    {
                        int[] dims = r.GetFieldValue<int[]>(ord);
                        return dims is { Length: >= 2 } ? new Size(dims[0], dims[1]) : Size.Empty;
                    }),

                [typeof(int[])] = new PostgresColumnSpec(
                    "INTEGER[] NULL",
                    NpgsqlDbType.Array | NpgsqlDbType.Integer,
                    v => v ?? DBNull.Value,
                    (r, ord) => r.IsDBNull(ord) ? null : r.GetFieldValue<int[]>(ord)),

                [typeof(byte[])] = new PostgresColumnSpec(
                    "BYTEA NULL",
                    NpgsqlDbType.Bytea,
                    v => v ?? DBNull.Value,
                    (r, ord) => r.IsDBNull(ord) ? null : r.GetFieldValue<byte[]>(ord)),

                [typeof(BitArray)] = new PostgresColumnSpec(
                    "BYTEA NULL",
                    NpgsqlDbType.Bytea,
                    v =>
                    {
                        if (v is not BitArray bits) return DBNull.Value;
                        byte[] bytes = new byte[(int)Math.Ceiling(bits.Length / 8d)];
                        bits.CopyTo(bytes, 0);
                        return bytes;
                    },
                    (r, ord) => r.IsDBNull(ord) ? null : new BitArray(r.GetFieldValue<byte[]>(ord))),

                [typeof(Point[])] = new PostgresColumnSpec(
                    "JSONB NULL",
                    NpgsqlDbType.Jsonb,
                    v =>
                    {
                        if (v is not Point[] pts) return DBNull.Value;
                        int[][] pairs = new int[pts.Length][];
                        for (int i = 0; i < pts.Length; i++)
                            pairs[i] = new[] { pts[i].X, pts[i].Y };
                        return JsonSerializer.Serialize(pairs);
                    },
                    (r, ord) =>
                    {
                        if (r.IsDBNull(ord)) return null;
                        int[][] pairs = JsonSerializer.Deserialize<int[][]>(r.GetString(ord));
                        if (pairs == null) return null;
                        Point[] pts = new Point[pairs.Length];
                        for (int i = 0; i < pairs.Length; i++)
                            pts[i] = new Point(pairs[i][0], pairs[i][1]);
                        return pts;
                    }),

                [typeof(Stats)] = new PostgresColumnSpec(
                    "JSONB NULL",
                    NpgsqlDbType.Jsonb,
                    v =>
                    {
                        if (v is not Stats stats) return DBNull.Value;
                        Dictionary<int, int> dict = new Dictionary<int, int>(stats.Values.Count);
                        foreach (KeyValuePair<Stat, int> kv in stats.Values)
                            dict[(int)kv.Key] = kv.Value;
                        return JsonSerializer.Serialize(dict);
                    },
                    (r, ord) =>
                    {
                        if (r.IsDBNull(ord)) return null;
                        Dictionary<int, int> dict = JsonSerializer.Deserialize<Dictionary<int, int>>(r.GetString(ord));
                        Stats stats = new Stats();
                        if (dict != null)
                        {
                            foreach (KeyValuePair<int, int> kv in dict)
                                stats.Values[(Stat)kv.Key] = kv.Value;
                        }
                        return stats;
                    }),
            };
        }
    }
}
