namespace Game.Utility
{
    public static class HashUtils
    {
        public const int MajorPrime = 7199369;

        public static int BuildHash(int a, int b)
        {
            return a * MajorPrime + b;
        }

        public static int BuildHash(int a, int b, int c)
        {
            return (a * MajorPrime + b) * MajorPrime + c;
        }

        public static int BuildHash(int a, int b, int c, int d)
        {
            return ((a * MajorPrime + b) * MajorPrime + c) * MajorPrime + d;
        }

        public static int BuildHash(int a, int b, int c, int d, int e)
        {
            return (((a * MajorPrime + b) * MajorPrime + c) * MajorPrime + d) * MajorPrime + e;
        }

        public static int StringToHashCode(string str)
        {
            int hash1 = 5381;
            int hash2 = hash1;

            int c;
            int len = string.IsNullOrEmpty(str) ? 0 : str.Length;
            for(int i = 0; i < len;)
            {
                c = str[i++];
                if (c == 0)
                    break;
                hash1 = ((hash1 << 5) + hash1) ^ c;
                if (i >= len)
                    break;
                c = str[i++];
                if (c == 0)
                    break;
                hash2 = ((hash2 << 5) + hash2) ^ c;
            }

            return (int)(hash1 + (hash2 * 1566083941));
        }
    }
}