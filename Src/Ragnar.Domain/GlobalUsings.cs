global using System.Collections.Concurrent;
global using System.Collections.ObjectModel;
global using System.ComponentModel.DataAnnotations;
global using System.Diagnostics;
global using System.Security.Cryptography;
global using System.Text;

global using Ardalis.GuardClauses;

global using FluentValidation;

global using Microsoft.Extensions.AI;

global using OllamaSharp;

global using Qdrant.Client.Grpc;

global using Ragnar.Domain.Enums;
global using Ragnar.Domain.Models;
global using Ragnar.Domain.Options;
global using Ragnar.Domain.Validation;

global using Spectre.Console;

global using ValidationException = FluentValidation.ValidationException;
