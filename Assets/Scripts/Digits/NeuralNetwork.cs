using UnityEngine;

public class NeuralNetwork
{
    private readonly int[] _neurons = { 784, 16, 16, 10 };
    private float _learningRate;
    private int _batchSize;

    private float[][,] _weights;

    private float[][] _biases;

    public NeuralNetwork(float learningRate = 1.0f, int batchSize = 32)
    {
        _learningRate = learningRate;
        _batchSize = batchSize;

        float[] initialisationLimits = new float[3];

        for (int i = 0; i < 3; ++i)
        {
            initialisationLimits[i] = Mathf.Sqrt(6.0f / (_neurons[i] + _neurons[i + 1]));
        }

        _weights = new float[3][,];
        _biases = new float[3][];

        for (int i = 0; i < 3; ++i)
        {
            int rows = _neurons[i];
            int cols = _neurons[i + 1];
            float limit = initialisationLimits[i];

            _biases[i] = new float[cols];
            _weights[i] = new float[rows, cols];

            for (int row = 0; row < rows; ++row)
            {
                for (int col = 0; col < cols; ++col)
                {
                    _weights[i][row, col] = Random.Range(-limit, limit);
                }
            }
        }
    }

    private static float Sigmoid(float x)
    {
        if (x < -45f)
        {
            return .0f;
        }
        else if (x > 45f)
        {
            return 1.0f;
        }
        return 1.0f / (1.0f + Mathf.Exp(-x));
    }

    private static float SigmoidD(float x)
    {
        return x * (1.0f - x);
    }

    private static float[] Layer(float[] x, float[,] w, float[] b)
    {
        float[] output = new float[b.Length];

        for (int i = 0; i < output.Length; ++i)
        {
            float sum = b[i];

            for (int j = 0; j < x.Length; ++j)
            {
                sum += x[j] * w[j, i];
            }

            output[i] = Sigmoid(sum);
        }

        return output;
    }

    private (float[][] output, float[][] l1, float[][] l2) Forward(float[][] x)
    {
        int batch_size = x.Length;

        float[][] l1 = new float[batch_size][];
        float[][] l2 = new float[batch_size][];
        float[][] output = new float[batch_size][];

        for (int i = 0; i < batch_size; ++i)
        {
            l1[i] = Layer(x[i], _weights[0], _biases[0]);
            l2[i] = Layer(l1[i], _weights[1], _biases[1]);
            output[i] = Layer(l2[i], _weights[2], _biases[2]);
        }

        return (output, l1, l2);
    }

    private static float Cost(float[][] output, int[] y)
    {
        float total = .0f;

        for (int i = 0; i < output.Length; ++i)
        {
            for (int j = 0; j < output[i].Length; ++j)
            {
                float target = (j == y[i]) ? 1.0f : .0f;
                float error = output[i][j] - target;
                total += error * error;
            }
        }

        return total / output.Length;
    }

    private static float[][] OutputDelta(float[][] output, int[] y)
    {
        float[][] delta = new float[output.Length][];

        for (int i = 0; i < output.Length; ++i)
        {
            delta[i] = new float[output[i].Length];

            for (int j = 0; j < output[i].Length; ++j)
            {
                float target = (j == y[i]) ? 1f : 0f;
                float error = output[i][j] - target;
                delta[i][j] = 2f * error * SigmoidD(output[i][j]);
            }
        }

        return delta;
    }

    private static float[][] HiddenDelta(float[][] nextDelta, float[,] w, float[][] layer)
    {
        float[][] delta = new float[layer.Length][];

        for (int i = 0; i < layer.Length; ++i)
        {
            delta[i] = new float[layer[i].Length];

            for (int j = 0; j < layer[i].Length; ++j)
            {

                float sum = .0f;

                for (int k = 0; k < nextDelta[i].Length; ++k)
                {
                    sum += nextDelta[i][k] * w[j, k];
                }

                delta[i][j] = sum * SigmoidD(layer[i][j]);
            }
        }

        return delta;
    }

    private void UpdateLayer(float[,] w, float[] b, float[][] input, float[][] delta)
    {
        float step = _learningRate / input.Length;

        for (int i = 0; i < input.Length; ++i)
        {
            for (int j = 0; j < b.Length; ++j)
            {
                for (int k = 0; k < input[i].Length; ++k)
                {
                    w[k, j] -= step * input[i][k] * delta[i][j];
                }

                b[j] -= step * delta[i][j];
            }
        }
    }

    private void Backprop(float[][] output, float[][] l1, float[][] l2, float[][] x, int[] y)
    {
        float[][] d3 = OutputDelta(output, y);
        float[][] d2 = HiddenDelta(d3, _weights[2], l2);
        float[][] d1 = HiddenDelta(d2, _weights[1], l1);

        UpdateLayer(_weights[2], _biases[2], l2, d3);
        UpdateLayer(_weights[1], _biases[1], l1, d2);
        UpdateLayer(_weights[0], _biases[0], x, d1);
    }

    private float TrainBatch(float[][] x, int[] y)
    {
        var (output, l1, l2) = Forward(x);
        Backprop(output, l1, l2, x, y);
        return Cost(output, y);
    }

    private static int ArgMax(float[] values)
    {
        int best = 0;
        for (int i = 1; i < values.Length; ++i)
        {
            if (values[i] > values[best]) best = i;
        }
        return best;
    }

    private float Test(float[][] x, int[] y)
    {
        float[][] output = Forward(x).output;
        int correct = 0;

        for (int i = 0; i < output.Length; ++i)
        {
            if (ArgMax(output[i]) == y[i]) ++correct;
        }

        return (float)correct / output.Length;
    }

    private static void Shuffle(int[] values)
    {
        for (int i = values.Length - 1; i > 0; --i)
        {
            int j = Random.Range(0, i + 1);
            int temp = values[i];
            values[i] = values[j];
            values[j] = temp;
        }
    }
    
    public void Train(float[][] xTrain, int[] yTrain, float[][] xTest, int[] yTest, int epochs = 20)
    {
        Debug.Log($"Accuracy before training: {Test(xTest, yTest)}");

        int[] order = new int[xTrain.Length];
        for (int i = 0; i < order.Length; ++i) order[i] = i;

        for (int epoch = 0; epoch < epochs; ++epoch)
        {
            Shuffle(order);
            float totalCost = .0f;

            for (int i = 0; i < order.Length; i += _batchSize)
            {
                int size = Mathf.Min(_batchSize, order.Length - i);
                float[][] xBatch = new float[size][];
                int[] yBatch = new int[size];

                for (int j = 0; j < size; ++j)
                {
                    int idx = order[i + j];
                    xBatch[j] = xTrain[idx];
                    yBatch[j] = yTrain[idx];
                }

                totalCost += TrainBatch(xBatch, yBatch) * size;
            }

            float accuracy = Test(xTest, yTest);
            Debug.Log($"Epoch {epoch + 1} out of {epochs} : \n \t cost = {totalCost / xTrain.Length} \n \t accuracy={accuracy}");
        }
    }
}
