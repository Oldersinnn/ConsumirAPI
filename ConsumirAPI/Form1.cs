using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Http.Headers; // Necesario para AuthenticationHeaderValue

namespace ConsumirAPI
{
    public partial class Form1 : Form
    {
        private readonly HttpClient _httpClient = new HttpClient();
        private const string BaseUrl = "https://localhost:7197/";
        private string _jwtToken = string.Empty;

        public Form1()
        {
            InitializeComponent();
            _httpClient.BaseAddress = new Uri(BaseUrl);
            this.Text = "Consumir API Pokémon (JWT)";

            // --- CONEXIÓN DE EVENTOS (Asegúrate de que tus controles tengan estos nombres) ---
            this.Load += new EventHandler(Form1_Load);
            this.btnLogin.Click += new EventHandler(btnLogin_Click);
            this.btnGetPokemons.Click += new EventHandler(btnGetPokemons_Click);
        }

        // Inicializa el estado de los controles
        private void Form1_Load(object sender, EventArgs e)
        {
            // Opcional: Establecer valores por defecto para pruebas rápidas
            txtUsername.Text = "";
            txtPassword.Text = "";
            lblTokenStatus.Text = "Estado: Desconectado";
            lblUserAccess.Text = "Usuario de acceso: N/A";
            dgvPokemons.DataSource = null;
        }

        // --- 1. CLASES DE DATOS --- (Mantener las que ya tienes)

        // Clase para enviar la solicitud de Login
        public class LoginRequest
        {
            [JsonPropertyName("username")]
            public string Username { get; set; } = string.Empty;
            [JsonPropertyName("password")]
            public string Password { get; set; } = string.Empty;
        }

        // Clase para recibir la respuesta del Login
        public class LoginResponse
        {
            [JsonPropertyName("token")]
            public string Token { get; set; } = string.Empty;
        }

        // Clase para deserializar la respuesta de la API de Pokémon (el array de Pokémon)
        public class PokemonModel
        {
            [JsonPropertyName("id")]
            public int Id { get; set; }
            [JsonPropertyName("name")]
            public string Name { get; set; } = string.Empty;
            [JsonPropertyName("type")]
            public string Type { get; set; } = string.Empty;
            [JsonPropertyName("level")]
            public int Level { get; set; }
            [JsonPropertyName("description")]
            public string Description { get; set; } = string.Empty;
        }

        // Clase para deserializar el objeto completo que devuelve PokemonController.GetPokemons()
        public class PokemonResponse
        {
            [JsonPropertyName("user")]
            public string User { get; set; } = string.Empty;
            [JsonPropertyName("data")]
            public List<PokemonModel> Data { get; set; } = new List<PokemonModel>();
        }

        // --- 2. MÉTODOS DE LA API ---

        // Método manejador del evento Click del botón de Login
        private async void btnLogin_Click(object sender, EventArgs e)
        {
            // Usar los valores de los TextBox para el login
            await Login(txtUsername.Text, txtPassword.Text);
        }

        public async Task Login(string username, string password)
        {
            lblTokenStatus.Text = "Estado: Intentando iniciar sesión...";

            // 1. Prepara la solicitud de Login
            var request = new LoginRequest { Username = username, Password = password };

            try
            {
                // 2. Envía la solicitud POST a api/Auth/login
                // Usa el endpoint relativo, la URL base se maneja en el constructor.
                var response = await _httpClient.PostAsJsonAsync("api/Auth/login", request);

                if (response.IsSuccessStatusCode)
                {
                    // 3. Lee el token de la respuesta
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var loginResult = JsonSerializer.Deserialize<LoginResponse>(responseContent);

                    _jwtToken = loginResult?.Token ?? string.Empty;

                    lblTokenStatus.Text = $"Estado: Conectado. Token OK. User: {username}";
                }
                else
                {
                    _jwtToken = string.Empty;
                    var errorContent = await response.Content.ReadAsStringAsync();
                    lblTokenStatus.Text = "Estado: Falló el Login";
                    MessageBox.Show($"Fallo al iniciar sesión: {response.StatusCode}\n{errorContent}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                lblTokenStatus.Text = "Estado: Error de Conexión";
                MessageBox.Show($"Ocurrió un error: {ex.Message}", "Error de Conexión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Método manejador del evento Click del botón Get Pokemons
        private async void btnGetPokemons_Click(object sender, EventArgs e)
        {
            await GetPokemons();
        }

        public async Task GetPokemons()
        {
            if (string.IsNullOrEmpty(_jwtToken))
            {
                MessageBox.Show("Debes iniciar sesión primero para obtener el token.", "Token Requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // 1. Establece la cabecera Authorization con el token
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _jwtToken);

                // 2. Envía la solicitud GET a api/Pokemon
                var response = await _httpClient.GetAsync("api/Pokemon");

                if (response.IsSuccessStatusCode)
                {
                    // 3. Lee la respuesta y la deserializa
                    var responseContent = await response.Content.ReadAsStringAsync();
                    var pokemonResult = JsonSerializer.Deserialize<PokemonResponse>(responseContent);

                    // 4. Muestra los datos en los controles
                    if (pokemonResult?.Data != null)
                    {
                        dgvPokemons.DataSource = pokemonResult.Data;
                        lblUserAccess.Text = $"Usuario de acceso: {pokemonResult.User}";
                    }
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    lblUserAccess.Text = "Acceso Denegado (401/403)";
                    dgvPokemons.DataSource = null;
                    MessageBox.Show($"Fallo al obtener Pokémons: {response.StatusCode}\n{errorContent}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                lblUserAccess.Text = "Error de Conexión al API";
                MessageBox.Show($"Ocurrió un error: {ex.Message}", "Error de Conexión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Form1_Load_1(object sender, EventArgs e)
        {

        }

        private void dgvPokemons_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            string id = dgvPokemons.SelectedCells[0].Value.ToString();
            string nombre = dgvPokemons.SelectedCells[1].Value.ToString();
            string tipo = dgvPokemons.SelectedCells[2].Value.ToString();
            string nivel = dgvPokemons.SelectedCells[3].Value.ToString();
            string descripcion = dgvPokemons.SelectedCells[4].Value.ToString();

        }
    }
}