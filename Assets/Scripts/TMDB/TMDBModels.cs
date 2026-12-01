using System;

[Serializable]
public class MovieSearchResponse
{
    public int page;
    public int total_pages;
    public int total_results;
    public MovieSearchResult[] results;
}

[Serializable]
public class MovieSearchResult
{
    public int id;
    public string title;
    public string poster_path;
}

[Serializable]
public class TMDBMovieDetailsResponse
{
    public int id;
    public string title;
    public string release_date;
    public string poster_path;
    public TMDBGenre[] genres;
    public TMDBCreditsResponse credits;
}

[Serializable]
public class TMDBGenre
{
    public int id;
    public string name;
}

// Credits

[Serializable]
public class TMDBCreditsResponse
{
    public TMDBCastMember[] cast;
    public TMDBCrewMember[] crew;
}

[Serializable]
public class TMDBCastMember
{
    public int id;
    public string name;
}

[Serializable]
public class TMDBCrewMember
{
    public int id;
    public string name;
    public string job;
}