public sealed class MoviePerson
{
    public int Id { get; }
    public string Name { get; }

    public MoviePerson(int id, string name)
    {
        Id = id;
        Name = name;
    }
}

public sealed class MovieData
{
    public int Id { get; }
    public string Title { get; }
    public string ReleaseDate { get; }
    public MoviePerson[] Cast { get; }
    public MoviePerson[] Directors { get; }
    public string[] Genres { get; }

    public MovieData(
        int id,
        string title,
        string releaseDate,
        MoviePerson[] cast,
        MoviePerson[] directors,
        string[] genres)
    {
        Id = id;
        Title = title;
        ReleaseDate = releaseDate;
        Cast = cast;
        Directors = directors;
        Genres = genres;
    }
}

public enum MovieCategory
{
    Actor,
    Director,
    ReleaseDecade,
    Genre
}

[System.Serializable]
public class MoviePuzzleData
{
    public MovieCategory Category;

    public int ConditionId;

    public string DisplayName;
}