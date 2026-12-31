using UnityEngine;

public class DigitsTrainer : MonoBehaviour
{

    [SerializeField] private int _epochs = 20;

    private NeuralNetwork _network;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        string folder = Application.streamingAssetsPath + "/mnist/";
        float[][] xTrain = MnistLoader.LoadImages(folder + "train-images-idx3-ubyte/train-images-idx3-ubyte");
        int[] yTrain = MnistLoader.LoadLabels(folder + "train-labels-idx1-ubyte/train-labels-idx1-ubyte");
        float[][] xTest = MnistLoader.LoadImages(folder + "t10k-images-idx3-ubyte/t10k-images-idx3-ubyte");
        int[] yTest = MnistLoader.LoadLabels(folder + "t10k-labels-idx1-ubyte/t10k-labels-idx1-ubyte");

        _network = new NeuralNetwork(batchSize: 32);
        _network.Train(xTrain, yTrain, xTest, yTest, _epochs);
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
