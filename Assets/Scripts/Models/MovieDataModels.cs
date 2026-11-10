public sealed class MovieEntryDetail
{
    public int Id { get; }
    public string Name { get; }

    public MovieEntryDetail(int id, string name)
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
    public MovieEntryDetail[] Cast { get; }
    public MovieEntryDetail[] Directors { get; }
    public MovieEntryDetail[] Genres { get; }

    public MovieData(
        int id,
        string title,
        string releaseDate,
        MovieEntryDetail[] cast,
        MovieEntryDetail[] directors,
        MovieEntryDetail[] genres)
    {
        Id = id;
        Title = title;
        ReleaseDate = releaseDate;
        Cast = cast;
        Directors = directors;
        Genres = genres;
    }
}