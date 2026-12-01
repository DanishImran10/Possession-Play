using Unity.Netcode;

public class MovieEntryDetail
{
    public int Id { get; }
    public string Name { get; }

    public MovieEntryDetail(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public MovieEntryDetail(NetworkMovieEntryDetail networkMovieEntryDetail)
    {
        Id = networkMovieEntryDetail.id;
        Name = networkMovieEntryDetail.name;
    }
}

public class MovieData
{
    public int Id { get; }
    public string Title { get; }
    public string ReleaseDate { get; }
    public string PosterPath { get; }
    public MovieEntryDetail[] Cast { get; }
    public MovieEntryDetail[] Directors { get; }
    public MovieEntryDetail[] Genres { get; }

    public MovieData(
        int id,
        string title,
        string releaseDate,
        string posterPath,
        MovieEntryDetail[] cast,
        MovieEntryDetail[] directors,
        MovieEntryDetail[] genres)
    {
        Id = id;
        Title = title;
        ReleaseDate = releaseDate;
        PosterPath = posterPath;
        Cast = cast;
        Directors = directors;
        Genres = genres;
    }

    public MovieData(NetworkMovieData networkMovieData)
    {
        Id = networkMovieData.id;
        Title = networkMovieData.title;
        ReleaseDate = networkMovieData.releaseDate;
        PosterPath = networkMovieData.posterPath;

        Cast = new MovieEntryDetail[networkMovieData.cast.Length];
        for (int i = 0; i < Cast.Length; i++)
            Cast[i] = new MovieEntryDetail(networkMovieData.cast[i]);

        Directors = new MovieEntryDetail[networkMovieData.directors.Length];
        for (int i = 0; i < Directors.Length; i++)
            Directors[i] = new MovieEntryDetail(networkMovieData.directors[i]);

        Genres = new MovieEntryDetail[networkMovieData.genres.Length];
        for (int i = 0; i < Genres.Length; i++)
            Genres[i] = new MovieEntryDetail(networkMovieData.genres[i]);
    }
}

public struct NetworkMovieData : INetworkSerializable
{
    public int id;
    public string title;
    public string releaseDate;
    public string posterPath;
    public NetworkMovieEntryDetail[] cast;
    public NetworkMovieEntryDetail[] directors;
    public NetworkMovieEntryDetail[] genres;

    public NetworkMovieData(MovieData movieData)
    {
        id = movieData.Id;
        title = movieData.Title;
        releaseDate = movieData.ReleaseDate;
        posterPath = movieData.PosterPath;

        cast = new NetworkMovieEntryDetail[movieData.Cast.Length];
        for (int i = 0; i < cast.Length; i++)
            cast[i] = new NetworkMovieEntryDetail(movieData.Cast[i]);

        directors = new NetworkMovieEntryDetail[movieData.Directors.Length];
        for (int i = 0; i < directors.Length; i++)
            directors[i] = new NetworkMovieEntryDetail(movieData.Directors[i]);

        genres = new NetworkMovieEntryDetail[movieData.Genres.Length];
        for (int i = 0; i < genres.Length; i++)
            genres[i] = new NetworkMovieEntryDetail(movieData.Genres[i]);
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref title);
        serializer.SerializeValue(ref releaseDate);
        serializer.SerializeValue(ref posterPath);
        serializer.SerializeValue(ref cast);
        serializer.SerializeValue(ref directors);
        serializer.SerializeValue(ref genres);
    }
}

public struct NetworkMovieEntryDetail : INetworkSerializable
{
    public int id;
    public string name;

    public NetworkMovieEntryDetail(MovieEntryDetail detail)
    {
        id = detail.Id;
        name = detail.Name;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref id);
        serializer.SerializeValue(ref name);
    }
}