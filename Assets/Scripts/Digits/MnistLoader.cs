using System.IO;

public static class MnistLoader
{
    public static float[][] LoadImages(string path)
    {
        using (var reader = new BinaryReader(File.OpenRead(path)))
        {
            CheckMagic(ReadBigEndianInt(reader), 2051, path);
            int count = ReadBigEndianInt(reader);
            int size = ReadBigEndianInt(reader) * ReadBigEndianInt(reader);

            var images = new float[count][];
            for (int i = 0; i < count; i++)
            {
                byte[] raw = reader.ReadBytes(size);
                images[i] = new float[size];
                for (int p = 0; p < size; p++)
                    images[i][p] = raw[p] / 255f;
            }
            return images;
        }
    }

    public static int[] LoadLabels(string path)
    {
        using (var reader = new BinaryReader(File.OpenRead(path)))
        {
            CheckMagic(ReadBigEndianInt(reader), 2049, path);
            int count = ReadBigEndianInt(reader);

            var labels = new int[count];
            for (int i = 0; i < count; i++) labels[i] = reader.ReadByte();
            return labels;
        }
    }

    static void CheckMagic(int actual, int expected, string path)
    {
        if (actual != expected)
            throw new InvalidDataException($"{path} is not the expected MNIST file (is it still zipped?)");
    }

    static int ReadBigEndianInt(BinaryReader reader)
    {
        byte[] b = reader.ReadBytes(4);
        return (b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3];
    }
}