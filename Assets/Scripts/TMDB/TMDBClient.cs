using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class TMDBClient
{
    private const string MovieBaseUrl = "https://api.themoviedb.org/3";
    private const string ImageBaseUrl = "https://image.tmdb.org/t/p/";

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

        string url = $"{MovieBaseUrl}/search/movie?query={encodedQuery}&language=en-US&include_adult=false";

        MovieSearchResponse response = await GetJsonAsync<MovieSearchResponse>(url);

        return response.results ?? Array.Empty<MovieSearchResult>();
    }

    public async Task<MovieData> GetMovieAsync(int movieId)
    {
        string url = $"{MovieBaseUrl}/movie/{movieId}" + "?append_to_response=credits,keywords" + "&language=en-US";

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

        var cast = new List<MovieEntryDetail>();
        var directors = new List<MovieEntryDetail>();
        var genres = new List<MovieEntryDetail>();
        var keywords = new List<string>();

        if (response.credits?.cast != null)
        {
            foreach (TMDBCastMember member in response.credits.cast)
            {
                cast.Add(new MovieEntryDetail(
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

                directors.Add(new MovieEntryDetail(
                    member.id,
                    member.name
                ));
            }
        }

        if (response.genres != null)
        {
            foreach (TMDBGenre genre in response.genres)
            {
                genres.Add(new MovieEntryDetail(
                    genre.id,
                    genre.name
                ));
            }
        }

        return new MovieData(
            response.id,
            response.title,
            response.release_date,
            response.poster_path,
            cast.ToArray(),
            directors.ToArray(),
            genres.ToArray()
        );
    }

    public async Task<Texture2D> LoadMoviePosterAsync(string posterPath, string sizeFormat)
    {
        if (string.IsNullOrEmpty(posterPath))
            return null;

        string imageUrl = $"{ImageBaseUrl}{sizeFormat}{posterPath}";

        // Posters are only displayed, so there is no need to keep a second copy of their pixels in memory
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(imageUrl, true))
        {
            var operation = request.SendWebRequest();

            var completionSource =
                new TaskCompletionSource<bool>();

            operation.completed += _ =>
                completionSource.TrySetResult(true);

            if (operation.isDone)
                completionSource.TrySetResult(true);

            await completionSource.Task;

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    $"Failed to load poster: {request.error}"
                );

                return null;
            }

            Texture2D texture =
                DownloadHandlerTexture.GetContent(request);

            return texture;
        }
    }
}