using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class TMDBClient
{
    private const string BaseUrl = "https://api.themoviedb.org/3";

    private string _accessToken;

    public TMDBClient(string accessToken)
    {
        _accessToken = accessToken;
    }

    public async Task<MovieSearchResult[]> SearchMoviesAsync(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("Movie search query cannot be empty.", nameof(query)
            );
        }

        string encodedQuery = UnityWebRequest.EscapeURL(query);

        string url = $"{BaseUrl}/search/movie?query={encodedQuery}&language=en-US";

        MovieSearchResponse response = await GetJsonAsync<MovieSearchResponse>(url);

        return response.results ?? Array.Empty<MovieSearchResult>();
    }

    public async Task<MovieData> GetMovieAsync(int movieId)
    {
        string url = $"{BaseUrl}/movie/{movieId}" + "?append_to_response=credits,keywords" + "&language=en-US";

        TMDBMovieDetailsResponse response = await GetJsonAsync<TMDBMovieDetailsResponse>(url);

        return ConvertToMovieData(response);
    }

    private async Task<T> GetJsonAsync<T>(string url)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("Authorization", $"Bearer {_accessToken}");

            request.SetRequestHeader("accept", "application/json");

            await SendWebRequestAsync(request);

            if (request.result != UnityWebRequest.Result.Success)
            {
                throw new Exception(
                    $"TMDB request failed. " +
                    $"HTTP status: {request.responseCode}. " +
                    $"Error: {request.error}. " +
                    $"Response: {request.downloadHandler?.text}"
                );
            }

            string json = request.downloadHandler.text;

            T response = JsonUtility.FromJson<T>(json);

            if (response == null)
            {
                throw new Exception("Failed to parse TMDB response.");
            }

            return response;
        }
    }

    private static Task<UnityWebRequestAsyncOperation> SendWebRequestAsync(UnityWebRequest request)
    {
        var completionSource = new TaskCompletionSource<UnityWebRequestAsyncOperation>();

        UnityWebRequestAsyncOperation operation = request.SendWebRequest();

        operation.completed += _ =>
        {
            completionSource.TrySetResult(operation);
        };

        // Handle the possibility that the operation has already completed.
        if (operation.isDone)
        {
            completionSource.TrySetResult(operation);
        }

        return completionSource.Task;
    }

    private static MovieData ConvertToMovieData(TMDBMovieDetailsResponse response)
    {
        if (response == null)
        {
            throw new ArgumentNullException(nameof(response));
        }

        var cast = new List<MoviePerson>();
        var directors = new List<MoviePerson>();
        var genres = new List<string>();
        var keywords = new List<string>();

        if (response.credits?.cast != null)
        {
            foreach (TMDBCastMember member in response.credits.cast)
            {
                cast.Add(new MoviePerson(
                    member.id,
                    member.name
                ));
            }
        }

        if (response.credits?.crew != null)
        {
            foreach (TMDBCrewMember member in response.credits.crew)
            {
                if (member.job != "Director")
                {
                    continue;
                }

                directors.Add(new MoviePerson(
                    member.id,
                    member.name
                ));
            }
        }

        if (response.genres != null)
        {
            foreach (TMDBGenre genre in response.genres)
            {
                genres.Add(genre.name);
            }
        }

        return new MovieData(
            response.id,
            response.title,
            response.release_date,
            cast.ToArray(),
            directors.ToArray(),
            genres.ToArray()
        );
    }
}