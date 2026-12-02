using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Pgvector;

#nullable disable

namespace TuneSpace.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RecommendationEngineOverhaul : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GenreMatchWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "ListenerScoreWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "LocationMatchWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "NewReleaseWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "RegisteredBandWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "SimilarArtistWeight",
                table: "DynamicScoringWeights");

            migrationBuilder.RenameColumn(
                name: "UndergroundBandWeight",
                table: "DynamicScoringWeights",
                newName: "Adventurousness");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                table: "RecommendationFeedbacks",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<Vector>(
                name: "UserPreferenceEmbedding",
                table: "RecommendationContexts",
                type: "vector(768)",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector(384)",
                oldNullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AdventurousnessSetByUser",
                table: "DynamicScoringWeights",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "FactorWeights",
                table: "DynamicScoringWeights",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Bands",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "LastFmUsername",
                table: "AspNetUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "ArtistEmbeddings",
                type: "vector(768)",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector(384)",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BandId",
                table: "ArtistEmbeddings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmbeddingModel",
                table: "ArtistEmbeddings",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ArtistEmbeddings_BandId",
                table: "ArtistEmbeddings",
                column: "BandId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ArtistEmbeddings_BandId",
                table: "ArtistEmbeddings");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "RecommendationFeedbacks");

            migrationBuilder.DropColumn(
                name: "AdventurousnessSetByUser",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "FactorWeights",
                table: "DynamicScoringWeights");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Bands");

            migrationBuilder.DropColumn(
                name: "LastFmUsername",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "BandId",
                table: "ArtistEmbeddings");

            migrationBuilder.DropColumn(
                name: "EmbeddingModel",
                table: "ArtistEmbeddings");

            migrationBuilder.RenameColumn(
                name: "Adventurousness",
                table: "DynamicScoringWeights",
                newName: "UndergroundBandWeight");

            migrationBuilder.AlterColumn<Vector>(
                name: "UserPreferenceEmbedding",
                table: "RecommendationContexts",
                type: "vector(384)",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector(768)",
                oldNullable: true);

            migrationBuilder.AddColumn<double>(
                name: "GenreMatchWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "ListenerScoreWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "LocationMatchWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "NewReleaseWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "RegisteredBandWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "SimilarArtistWeight",
                table: "DynamicScoringWeights",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AlterColumn<Vector>(
                name: "Embedding",
                table: "ArtistEmbeddings",
                type: "vector(384)",
                nullable: true,
                oldClrType: typeof(Vector),
                oldType: "vector(768)",
                oldNullable: true);
        }
    }
}
