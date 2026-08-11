namespace TableIt.Core.Tabulation;

/// <summary>Read-only access to the respondent x data-column matrix (the legacy darray), for one tabulation run.</summary>
public interface IRespondentMatrix
{
    int NumRespondents { get; }

    /// <summary>Both indices 0-based.</summary>
    double GetValue(int respondentIndex, int dataColumnIndex);
}

public sealed class InMemoryRespondentMatrix : IRespondentMatrix
{
    private readonly double[,] _values;

    public InMemoryRespondentMatrix(double[,] values) => _values = values;

    public int NumRespondents => _values.GetLength(0);

    public double GetValue(int respondentIndex, int dataColumnIndex) => _values[respondentIndex, dataColumnIndex];
}
